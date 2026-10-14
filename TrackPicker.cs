using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using PlanetJem.Audio;
using PlanetJem.Core;
using PlanetJem.Input;
using UnityEngine;
using CancellationToken = Il2CppSystem.Threading.CancellationToken;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Выбор трека на телефоне: ↑/↓ — листать, Enter — включить.
/// Список рисует PhoneListView.
/// </summary>
public sealed class TrackPicker : MonoBehaviour
{
    private RCC_DashboardInputs dash_;
    private AudioManager audio_;
    private PhoneListView view_;
    private float nextSearch_;

    private bool wasOpen_;
    private int selected_ = -1;
    private float nextRefresh_;
    private readonly List<string> names_ = new();

    private string lastBusyState_;
    private static bool dumped_;

    public TrackPicker(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        if (!FindObjects())
            return;

        PhoneInput.Suspended = IsPhoneBusy();
        PhoneInput.Tick();

        bool open = PhoneInput.PhoneOpen && !PhoneInput.Suspended;
        if (!open)
        {
            view_?.Hide();
            wasOpen_ = false;
            selected_ = -1;
            return;
        }

        var playlist = CurrentPlaylist(out var player);
        if (playlist?.Tracks == null || playlist.Tracks.Count == 0)
        {
            view_?.Hide();
            return;
        }

        int count = playlist.Tracks.Count;
        int current = player.CurrentTrackIndex;
        bool redraw = false;

        if (!wasOpen_ || selected_ < 0 || selected_ >= count)
        {
            wasOpen_ = true;
            selected_ = Mathf.Clamp(current, 0, count - 1);
            redraw = true;
        }

        if (PhoneInput.TapUp) { selected_ = (selected_ - 1 + count) % count; redraw = true; }
        if (PhoneInput.Raw.Pressed(InputActionId.NavDown)) { selected_ = (selected_ + 1) % count; redraw = true; }
        if (PhoneInput.Raw.Pressed(InputActionId.NavConfirm)) PlaySelected(player, playlist);

        // Раз в полсекунды — на случай, если трек сменился сам.
        if (redraw || Time.unscaledTime >= nextRefresh_)
        {
            nextRefresh_ = Time.unscaledTime + 0.5f;
            BuildNames(player, playlist);
            EnsureView();
            view_?.Show(names_, selected_, current);
        }
    }

    private void EnsureView()
    {
        if (view_ is { IsAlive: true })
            return;
        view_ = null;
        try
        {
            view_ = PhoneListView.Create(dash_.phoneNowPlaying);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to create track list: {e}");
        }
    }

    private void BuildNames(MusicPlayer player, MusicPlaylist playlist)
    {
        names_.Clear();
        var tracks = playlist.Tracks;
        for (int i = 0; i < tracks.Count; i++)
            names_.Add(TrackName(player, tracks[i]));
    }

    private bool FindObjects()
    {
        bool dashOk = dash_ is not null && !dash_.WasCollected && dash_ != null;
        bool audioOk = audio_ is not null && !audio_.WasCollected && audio_ != null;
        if (dashOk && audioOk)
            return true;

        if (!dashOk && dash_ is not null)
        {
            // Сцена сменилась — новый телефон всегда опущен, старый список уничтожен.
            PhoneInput.PhoneOpen = false;
            view_ = null;
        }

        if (Time.unscaledTime < nextSearch_)
            return false;
        nextSearch_ = Time.unscaledTime + 2f;

        if (!dashOk)
        {
            dash_ = null;
            var d = FindObjectOfType(Il2CppType.Of<RCC_DashboardInputs>());
            if (d != null)
            {
                dash_ = d.Cast<RCC_DashboardInputs>();
                Plugin.Debug("RCC_DashboardInputs found.");
                if (Plugin.Verbose.Value && !dumped_ && dash_.mobilePhone != null)
                {
                    dumped_ = true;
                    UiDump.Dump(dash_.mobilePhone);
                }
            }
        }
        if (!audioOk)
        {
            audio_ = null;
            var a = FindObjectOfType(Il2CppType.Of<AudioManager>());
            if (a != null) { audio_ = a.Cast<AudioManager>(); Plugin.Debug("AudioManager found."); }
        }
        return dash_ != null && audio_ != null;
    }

    private MusicPlaylist CurrentPlaylist(out MusicPlayer player)
    {
        player = audio_.Player;
        var library = player?.library_;
        return library?.GetPlaylist(player.State);
    }

    private void PlaySelected(MusicPlayer player, MusicPlaylist playlist)
    {
        if (selected_ < 0 || selected_ >= playlist.Tracks.Count)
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

    private static string TrackName(MusicPlayer player, MusicTrack track)
    {
        var info = player.library_?.GetTrackInfo(track.TrackId);
        return info?.TrackName ?? track.TrackId.ToString();
    }

    /// <summary>
    /// Телефон занят звонком/сюжетом — тогда ничего не перехватываем.
    /// Проверяем несколько признаков: игра выставляет их не во всех сценариях.
    /// </summary>
    private bool IsPhoneBusy()
    {
        bool busy =
            dash_.PhoneCallSequenceActive || dash_.blockPhone || dash_.uiphoneCall ||
            dash_.phoneCallAnim_inProgress || dash_.phoneCall_phoneCallingSequence ||
            IsActive(dash_.phoneCall) || IsActive(dash_.phoneCall_incoming) ||
            IsActive(dash_.phoneCall_outgoing) || IsActive(dash_.phoneCall_inProgress) ||
            (dash_.phoneHome != null && !dash_.phoneHome.activeInHierarchy);

        if (Plugin.Verbose.Value)
        {
            string state =
                $"seq={dash_.PhoneCallSequenceActive} block={dash_.blockPhone} uiCall={dash_.uiphoneCall} " +
                $"anim={dash_.phoneCallAnim_inProgress} calling={dash_.phoneCall_phoneCallingSequence} " +
                $"callObj={IsActive(dash_.phoneCall)} in={IsActive(dash_.phoneCall_incoming)} " +
                $"out={IsActive(dash_.phoneCall_outgoing)} talk={IsActive(dash_.phoneCall_inProgress)} " +
                $"home={IsActive(dash_.phoneHome)}";
            if (state != lastBusyState_)
            {
                lastBusyState_ = state;
                Plugin.Logger.LogInfo($"[f{Time.frameCount}] busy={busy} | {state}");
            }
        }
        return busy;
    }

    private static bool IsActive(GameObject go) => go != null && go.activeInHierarchy;
}
