using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using PlanetJem.Audio;
using PlanetJem.Core;
using PlanetJem.Phone;
using UnityEngine;
using CancellationToken = Il2CppSystem.Threading.CancellationToken;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Список треков на домашнем экране телефона (3.2.7) — виден сразу, как только телефон поднят.
/// Ввод перехватывает PhoneHooks, список рисует PhoneListView, уведомление о сообщениях — MessageBadge.
/// </summary>
public sealed class TrackPicker : MonoBehaviour
{
    public static TrackPicker Instance { get; private set; }

    /// <summary>Список сейчас на экране (телефон поднят, домашний экран, без звонков).</summary>
    public bool ListActive { get; private set; }

    private PhoneController phone_;
    private AudioManager audio_;
    private PhoneListView view_;
    private MessageBadge badge_;
    private float nextSearch_;

    private int selected_;
    private float nextRefresh_;
    private readonly List<string> names_ = new();
    private static bool dumped_;

    public TrackPicker(IntPtr ptr) : base(ptr) { }

    private void Awake() => Instance = this;

    private void Update()
    {
        if (!FindObjects())
        {
            ListActive = false;
            return;
        }

        if (!ListActive)
        {
            view_?.Hide();
            badge_?.Hide();
            return;
        }

        if (Time.unscaledTime >= nextRefresh_)
            Redraw();
    }

    /// <summary>Телефон поднят, на домашнем экране, без звонков и чужих меню.</summary>
    public bool CanUseList()
    {
        var phone = Phone();
        return phone != null && audio_ != null &&
               PhoneController.IsRaised &&
               phone.Screen == PhoneScreen.Home &&
               !phone.CallActive && !phone.CallSequenceActive && !phone.IsCallPromptOpen &&
               phone.foreignUiDepth_ == 0 && !phone.houseViewingActive_;
    }

    /// <summary>Включить/выключить список. При включении выбор встаёт на играющий трек.</summary>
    public void SetActive(bool active, PhoneController phone)
    {
        if (active == ListActive)
            return;

        if (active)
        {
            var playlist = CurrentPlaylist(out var player);
            if (playlist?.Tracks == null || playlist.Tracks.Count == 0)
                return;
            selected_ = Mathf.Clamp(player.CurrentTrackIndex, 0, playlist.Tracks.Count - 1);
            ListActive = true;
            Plugin.Debug($"List: show at {selected_ + 1}/{playlist.Tracks.Count}");
            Redraw();
        }
        else
        {
            ListActive = false;
            view_?.Hide();
            badge_?.Hide();
            PhoneHooks.RestoreNativeMenu(phone);
            Plugin.Debug("List: hide");
        }

        if (phone != null)
            phone.promptsDirty_ = true;
    }

    public void Move(int delta)
    {
        var playlist = CurrentPlaylist(out _);
        int count = playlist?.Tracks?.Count ?? 0;
        if (count == 0)
            return;
        selected_ = Mathf.Clamp(selected_ + delta, 0, count - 1);
        Redraw();
    }

    public bool SelectedIsCurrent()
    {
        var player = audio_?.Player;
        return player != null && player.CurrentTrackIndex == selected_;
    }

    public int MessageCount(PhoneController phone) => phone?.texts_?.Count ?? 0;

    public void PlaySelected()
    {
        var playlist = CurrentPlaylist(out var player);
        if (playlist?.Tracks == null || selected_ >= playlist.Tracks.Count)
            return;
        if (player.IsTransitioning)
        {
            Plugin.Debug("Player is busy (transition), try again.");
            return;
        }

        var track = playlist.Tracks[selected_];
        var selection = new MusicPlayer.TrackSelection(track, selected_, new ResourceHandle<AudioClip>());
        var cts = player.playbackCts_;
        var token = cts != null ? cts.Token : new CancellationToken();

        Plugin.Debug($"Play {selected_ + 1}: {TrackName(player, track)}");
        player.PlaySelectionAsync(playlist, selection, true, token);
        nextRefresh_ = 0f;
    }

    private void Redraw()
    {
        nextRefresh_ = Time.unscaledTime + 0.5f;
        var playlist = CurrentPlaylist(out var player);
        if (playlist?.Tracks == null)
            return;

        names_.Clear();
        for (int i = 0; i < playlist.Tracks.Count; i++)
            names_.Add(TrackName(player, playlist.Tracks[i]));

        EnsureViews();
        view_?.Show(names_, selected_, player.CurrentTrackIndex, PhoneHooks.Accent);

        int messages = MessageCount(Phone());
        if (messages > 0)
            badge_?.Show(messages, KeyLabel(Plugin.MessagesKey.Value), PhoneHooks.Accent);
        else
            badge_?.Hide();
    }

    private static string KeyLabel(KeyCode key) => key switch
    {
        >= KeyCode.Alpha0 and <= KeyCode.Alpha9 => ((int)(key - KeyCode.Alpha0)).ToString(),
        _ => key.ToString(),
    };

    private void EnsureViews()
    {
        try
        {
            if (view_ is not { IsAlive: true })
                view_ = PhoneListView.Create(Phone());
            if (badge_ is not { IsAlive: true })
                badge_ = MessageBadge.Create(Phone());
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to create phone UI: {e}");
        }
    }

    private PhoneController Phone()
    {
        if (phone_ is not null && !phone_.WasCollected && phone_ != null)
            return phone_;
        phone_ = null;
        var instance = PhoneController.instance_;
        if (instance != null)
        {
            phone_ = instance;
            view_ = null;
            badge_ = null;
            ListActive = false;
            Plugin.Debug("PhoneController found.");
            if (Plugin.Verbose.Value && !dumped_)
            {
                dumped_ = true;
                UiDump.Dump(phone_.transform);
            }
        }
        return phone_;
    }

    private bool FindObjects()
    {
        if (Phone() == null)
            return false;

        if (audio_ is not null && !audio_.WasCollected && audio_ != null)
            return true;
        audio_ = null;

        if (Time.unscaledTime < nextSearch_)
            return false;
        nextSearch_ = Time.unscaledTime + 2f;

        var a = FindObjectOfType(Il2CppType.Of<AudioManager>());
        if (a != null)
        {
            audio_ = a.Cast<AudioManager>();
            Plugin.Debug("AudioManager found.");
        }
        return audio_ != null;
    }

    private MusicPlaylist CurrentPlaylist(out MusicPlayer player)
    {
        player = audio_?.Player;
        var library = player?.library_;
        return library?.GetPlaylist(player.State);
    }

    private static string TrackName(MusicPlayer player, MusicTrack track)
    {
        var info = player.library_?.GetTrackInfo(track.TrackId);
        return info?.TrackName ?? track.TrackId.ToString();
    }
}
