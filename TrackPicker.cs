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
/// Список треков на домашнем экране телефона (3.2.7).
/// Фокус попадает в список по ↓ с последней строки меню, выходит по ↑ с первого трека.
/// Ввод перехватывает PhoneHooks, список рисует PhoneListView.
/// </summary>
public sealed class TrackPicker : MonoBehaviour
{
    public static TrackPicker Instance { get; private set; }

    public bool ListActive { get; private set; }

    private PhoneController phone_;
    private AudioManager audio_;
    private PhoneListView view_;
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

        if (ListActive && !CanUseList())
            ExitList("phone not available");

        if (!ListActive)
        {
            view_?.Hide();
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

    /// <summary>Ниже текущей строки фокуса нет видимых строк (скрытые пункты меню, например «Сообщения» без сообщений, не считаем).</summary>
    public bool IsFocusOnLastRow()
    {
        var phone = Phone();
        int count = phone.FocusCount;
        for (int i = phone.focus_ + 1; i < count; i++)
            if (phone.IsFocusVisible(i))
                return false;
        return true;
    }

    public void EnterList()
    {
        var playlist = CurrentPlaylist(out var player);
        if (playlist?.Tracks == null || playlist.Tracks.Count == 0)
            return;

        selected_ = Mathf.Clamp(player.CurrentTrackIndex, 0, playlist.Tracks.Count - 1);
        ListActive = true;
        Plugin.Debug($"List: enter at {selected_ + 1}/{playlist.Tracks.Count}");
        RefreshPhone();
        Redraw();
    }

    public void ExitList(string reason)
    {
        if (!ListActive)
            return;
        ListActive = false;
        view_?.Hide();
        Plugin.Debug($"List: exit ({reason})");
        RefreshPhone();
    }

    public void Move(int delta)
    {
        var playlist = CurrentPlaylist(out _);
        int count = playlist?.Tracks?.Count ?? 0;
        if (count == 0)
            return;

        int next = selected_ + delta;
        if (next < 0)
        {
            ExitList("up from top");
            return;
        }
        selected_ = Mathf.Min(next, count - 1);
        Redraw();
    }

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

        EnsureView();
        view_?.Show(names_, selected_, player.CurrentTrackIndex);
    }

    /// <summary>Перерисовать родные строки меню и подсказки (цвет фокуса, Pause/Play).</summary>
    private void RefreshPhone()
    {
        var phone = Phone();
        if (phone == null)
            return;
        phone.promptsDirty_ = true;
        phone.RefreshHome();
    }

    private void EnsureView()
    {
        if (view_ is { IsAlive: true })
            return;
        view_ = null;
        try
        {
            view_ = PhoneListView.Create(Phone());
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to create track list: {e}");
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
