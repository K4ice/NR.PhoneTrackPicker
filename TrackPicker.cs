using System;
using Il2CppInterop.Runtime;
using PlanetJem.Audio;
using PlanetJem.Core;
using PlanetJem.Input;
using UnityEngine;
using CancellationToken = Il2CppSystem.Threading.CancellationToken;

namespace NR.PhoneTrackPicker;

/// <summary>
/// Этап 2: выбор трека без своего интерфейса. Выбранный трек показывается
/// в родной строке названия на телефоне, Enter — включить.
/// </summary>
public sealed class TrackPicker : MonoBehaviour
{
    private RCC_DashboardInputs dash_;
    private AudioManager audio_;
    private float nextSearch_;

    private int selected_ = -1;
    private float previewUntil_;
    private bool previewShown_;

    private string lastBusyState_;

    public TrackPicker(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        if (!FindObjects())
            return;

        PhoneInput.Suspended = IsPhoneBusy();
        PhoneInput.Tick();

        if (!PhoneInput.PhoneOpen || PhoneInput.Suspended)
        {
            if (previewShown_)
                RestoreNowPlaying();
            selected_ = -1;
            return;
        }

        if (PhoneInput.TapUp)
            Move(-1);
        if (PhoneInput.Raw.Pressed(InputActionId.NavDown))
            Move(+1);
        if (PhoneInput.Raw.Pressed(InputActionId.NavConfirm))
            PlaySelected();

        if (previewShown_ && Time.unscaledTime > previewUntil_)
            RestoreNowPlaying();
    }

    private bool FindObjects()
    {
        bool dashOk = dash_ is not null && !dash_.WasCollected && dash_ != null;
        bool audioOk = audio_ is not null && !audio_.WasCollected && audio_ != null;
        if (dashOk && audioOk)
            return true;

        if (!dashOk && dash_ is not null)
        {
            // Сцена сменилась — новый телефон всегда опущен.
            PhoneInput.PhoneOpen = false;
            previewShown_ = false;
        }

        if (Time.unscaledTime < nextSearch_)
            return false;
        nextSearch_ = Time.unscaledTime + 2f;

        if (!dashOk)
        {
            dash_ = null;
            var d = FindObjectOfType(Il2CppType.Of<RCC_DashboardInputs>());
            if (d != null) { dash_ = d.Cast<RCC_DashboardInputs>(); Plugin.Debug("RCC_DashboardInputs found."); }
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

    private void Move(int delta)
    {
        var playlist = CurrentPlaylist(out var player);
        int count = playlist?.Tracks?.Count ?? 0;
        if (count == 0)
        {
            Plugin.Debug("No playlist to pick from.");
            return;
        }

        if (selected_ < 0 || selected_ >= count)
            selected_ = Mathf.Clamp(player.CurrentTrackIndex, 0, count - 1);
        selected_ = ((selected_ + delta) % count + count) % count;

        string name = TrackName(player, playlist.Tracks[selected_]);
        dash_.phoneNowPlaying.SetText($"> {selected_ + 1}/{count}  {name}");
        previewShown_ = true;
        previewUntil_ = Time.unscaledTime + Plugin.PreviewSeconds.Value;
        Plugin.Debug($"Selected {selected_ + 1}/{count}: {name}");
    }

    private void PlaySelected()
    {
        if (selected_ < 0)
            return;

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

        selected_ = -1;
        previewShown_ = false; // строку обновит сама игра, когда трек сменится
    }

    private void RestoreNowPlaying()
    {
        previewShown_ = false;
        var now = audio_.Player?.NowPlaying;
        if (now != null && dash_.phoneNowPlaying != null)
            dash_.phoneNowPlaying.SetText(now.TrackName);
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
                $"home={IsActive(dash_.phoneHome)} carMenu={dash_.carMenu_active}";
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
