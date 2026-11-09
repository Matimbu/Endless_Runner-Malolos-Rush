using UnityEngine;

public sealed partial class HeritageReelPlayer
{
    AudioSource reelMusic;
    AudioClip[] reelMusicClips;
    int activeMusicCue = -1;
    bool musicPaused;


    bool mainMusicSuppressed;
    void BuildReelMusic()
    {
        // Keep the main track position, but mute it while the reel owns music.
        // Closing the reel releases the shared audio manager suppression.
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        if (def.musicTimeline != null)
        {
            reelMusic = gameObject.AddComponent<AudioSource>();
            reelMusic.playOnAwake=false;reelMusic.spatialBlend=0;reelMusic.ignoreListenerPause=true;reelMusic.pitch=1;
            reelMusic.mute = false;
        if (AudioManager.Instance != null) { AudioManager.Instance.SetReelMusicActive(true); mainMusicSuppressed=true; }
            return;
        }
        if (def.musicCues == null || def.musicCues.Length == 0) return;
        reelMusicClips = new AudioClip[def.musicCues.Length];
        bool any = false;
        for (int i = 0; i < reelMusicClips.Length; i++)
        {
            var cue = def.musicCues[i];
            if (cue == null || string.IsNullOrEmpty(cue.resource)) continue;
            reelMusicClips[i] = Resources.Load<AudioClip>(cue.resource);
            if (reelMusicClips[i] != null) reelMusicClips[i].LoadAudioData();
            any |= reelMusicClips[i] != null;
        }
        if (!any) return;
        reelMusic = gameObject.AddComponent<AudioSource>();
        reelMusic.playOnAwake = false;
        reelMusic.spatialBlend = 0f;
        reelMusic.loop = true;
        reelMusic.ignoreListenerPause = true;
        if (def.separateStampSound) BuildStampSound();
        reelMusic.mute = false;
        if (AudioManager.Instance != null) { AudioManager.Instance.SetReelMusicActive(true); mainMusicSuppressed=true; }
    }

    void ResetReelMusic()
    {
        if (reelMusic == null) return;
        reelMusic.Stop();
        activeMusicCue = -1;
        musicPaused = false;
        if (stampSound != null) stampSound.Stop();
        activeStampShot = -1;
    }

    void TickReelMusic(bool seek)
    {
        if (reelMusic == null) return;
        if (masterDirector != null) { UpdateTimelineMusicVolume(); return; }
        if (done) { reelMusic.Stop(); activeMusicCue = -1; return; }
        int selected = -1;
        float start = -1f, next = def.TotalDuration;
        for (int i = 0; i < def.musicCues.Length; i++)
        {
            var cue = def.musicCues[i];
            if (cue == null || cue.shot < 1 || cue.shot > def.shots.Length || reelMusicClips[i] == null) continue;
            float at = shotStarts[cue.shot - 1] + cue.at;
            float length = CueLength(i);
            if (at > t) next = Mathf.Min(next, at);
            if (cue.oneShot && t >= at + length * ReelRate) continue;
            if (at <= t && at >= start) { selected = i; start = at; }
        }
        if (selected < 0) { reelMusic.Stop(); activeMusicCue = -1; return; }
        var selectedCue = def.musicCues[selected];
        var clip = reelMusicClips[selected];
        float elapsed = Mathf.Max(0f, t - start) / ReelRate;
        float fadeStart = start;
        if (selectedCue.oneShot) next = Mathf.Min(next, start + CueLength(selected) * ReelRate);
        else
        {
            for (int i = 0; i < def.musicCues.Length; i++)
            {
                var cue = def.musicCues[i];
                if (cue == null || !cue.oneShot || cue.shot < 1 || cue.shot > def.shots.Length || reelMusicClips[i] == null) continue;
                float at = shotStarts[cue.shot - 1] + cue.at;
                if (at >= start && at < t)
                {
                    elapsed -= Mathf.Clamp((t - at) / ReelRate, 0f, CueLength(i));
                    if (at + CueLength(i) * ReelRate <= t) fadeStart = Mathf.Max(fadeStart, at + CueLength(i) * ReelRate);
                }
            }
        }
        bool changed = selected != activeMusicCue;
        if (changed)
        {
            reelMusic.Stop();
            reelMusic.clip = clip;
            reelMusic.loop = !selectedCue.oneShot;
            activeMusicCue = selected;
        }
        if (changed || seek)
        {
            reelMusic.Play();
            reelMusic.time = selectedCue.clipOffset + (selectedCue.oneShot ? Mathf.Min(elapsed, CueLength(selected)) : Mathf.Repeat(Mathf.Max(0f, elapsed), CueLength(selected)));
            if (Paused) reelMusic.Pause();
            musicPaused = Paused;
        }
        if (Paused)
        {
            if (reelMusic.isPlaying) reelMusic.Pause();
            musicPaused = true;
        }
        else if (musicPaused) { reelMusic.UnPause(); if (!reelMusic.isPlaying) reelMusic.Play(); musicPaused = false; }
        var manager = AudioManager.Instance;
        float volume = manager == null ? 1f : (manager.IsMuted || manager.MusicMuted ? 0f : manager.MusicVolume);
        // Fade the outgoing cue just before a shot boundary, incoming cue just after it.
        float attack = selectedCue.oneShot ? .015f : .4f;
        float release = selectedCue.oneShot ? .06f : .4f;
        float fade = Mathf.Min(Mathf.Clamp01((t - fadeStart) / (attack * ReelRate)), Mathf.Clamp01((next - t) / (release * ReelRate)));
        reelMusic.volume = def.musicVolume * volume * fade;
    }

    float CueLength(int index)
    {
        var cue = def.musicCues[index];
        float available = Mathf.Max(.01f, reelMusicClips[index].length - cue.clipOffset);
        return cue.duration > 0f ? Mathf.Min(available, cue.duration) : available;
    }

    void DestroyReelMusic()
    {
        if (mainMusicSuppressed && AudioManager.Instance != null) { AudioManager.Instance.SetReelMusicActive(false); mainMusicSuppressed=false; }
        if (reelMusic != null) reelMusic.Stop();
        if (stampSound != null) stampSound.Stop();
    }
}








