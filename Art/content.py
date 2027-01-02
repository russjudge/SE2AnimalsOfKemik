"""Material definitions, the manifest and the sounds for ..\\Content\\Kemik. Run by build.ps1 after the models:
   python content.py <scratch folder with the unpacked bird and mount audio>"""
import os, sys, json, shutil, glob
HERE = os.path.dirname(os.path.abspath(__file__)); B = os.path.join(HERE, 'build'); OUT = os.path.join(HERE, '..', 'Content', 'Kemik'); A = os.path.join(HERE, '..', 'assets')
MODELS = ['Tricheliped', 'Vorathorn', 'Windmare', 'Skrillhop', 'Glimmerwing', 'Leviathan', 'Saddle', 'Trap', 'Containment', 'Relay', 'Desk']
GLOW = {'Desk': 6, 'Relay': 8, 'Trap': 8, 'Glimmerwing': 6, 'Windmare': 4}


def guid(model, what): return f'b3e51f70-6a2c-4c1d-8e0f-5d94a7c2{model:02d}{what:02d}'


def material(path, kind, g, state, tex, extra):
    d = {'$Bundles': {'System.Runtime': '1.0.0.0', 'VRage': '2.0.1.2878'}, '$Type': f'VRage:Keen.VRage.Core.Render.Materials.Templates.{kind}ObjectBuilder',
         '$Value': {'Guid': g, 'DefaultState': state, 'PinTextures': False, 'ColorMetalTexture': '{G}' + tex[0], 'NormalRoughnessTexture': '{G}' + tex[1], 'ExtensionsTexture': '{G}' + tex[2], **extra}}
    json.dump(d, open(path, 'w', newline='\n'), indent=2)


# which of the given recordings becomes which sound (name the plugin uses <- file)
SOUNDS = {
    'tri_scuttle': 'alien-tripod-audio/scuttle-loop.wav', 'tri_leap': 'alien-tripod-audio/leap-attack.wav', 'tri_touchdown': 'alien-tripod-audio/leap-touchdown.wav',
    'tri_recover': 'alien-tripod-audio/missed-attack-recovery.wav', 'tri_burrow': 'alien-tripod-audio/burrow.wav',
    'vor_idle': 'alien-tree-audio-v2/idle.wav', 'vor_attack': 'alien-tree-audio-v2/attack-extend.wav', 'vor_retract': 'alien-tree-audio-v2/miss-retract.wav',
    'fly_hover': 'dragonfly-flight-audio-v3/Hover.wav', 'fly_forward_flight': 'dragonfly-flight-audio-v3/Forward_Flight.wav', 'fly_bank_left': 'dragonfly-flight-audio-v3/Bank_Left.wav',
    'fly_bank_right': 'dragonfly-flight-audio-v3/Bank_Right.wav', 'fly_climb_flight': 'dragonfly-flight-audio-v3/Climb_Flight.wav', 'fly_dive_flight': 'dragonfly-flight-audio-v3/Dive_Flight.wav',
    'fly_glide_flight': 'dragonfly-flight-audio-v3/Glide_Flight.wav', 'fly_glide_bank_left': 'dragonfly-flight-audio-v3/Glide_Bank_Left.wav', 'fly_glide_bank_right': 'dragonfly-flight-audio-v3/Glide_Bank_Right.wav',
    'fly_hover_to_glide': 'dragonfly-flight-audio-v3/Hover_To_Glide.wav', 'fly_glide_to_hover': 'dragonfly-flight-audio-v3/Glide_To_Hover.wav', 'fly_dive_to_glide': 'dragonfly-flight-audio-v3/Dive_To_Glide.wav',
    'fly_pulse': 'dragonfly-flight-audio-v3/Pulse_Sync_Optional.wav',
    'lev_fly': 'leviathan-audio/leviathan-fly-heavy-wingbeat-loop-v3.wav', 'lev_climb': 'leviathan-audio/leviathan-climb-heavy-wingbeat-loop.wav', 'lev_thump': 'leviathan-audio/leviathan-wingbeat-thump-one-shot.wav',
    'lev_dive_air': 'leviathan-audio/leviathan-dive-air.wav', 'lev_dive_rock': 'leviathan-audio/leviathan-dive-rock-rumble.wav', 'lev_underground': 'leviathan-audio/leviathan-underground-rumble-loop.wav',
    'trap_activate': 'containment_audio/capture-pod-activate.wav', 'trap_dock': 'containment_audio/capture-pod-dock.wav', 'trap_hold': 'containment_audio/capture-pod-field-hold.wav',
    'trap_transfer': 'containment_audio/capture-pod-transfer.wav', 'hatch_close': 'containment_audio/containment-hatch-close.wav', 'hatch_open': 'containment_audio/containment-hatch-open.wav',
    'relay_hum': 'active-hum.wav',
    'music_stampede': 'ambiance/Stampede of the Mustangs.mp3', 'music_countdown': 'ambiance/Final Countdown.mp3', 'music_triumph': "ambiance/Horizon's Triumph.mp3",
}

if __name__ == '__main__':
    scratch = sys.argv[1] if len(sys.argv) > 1 else ''
    os.makedirs(os.path.join(OUT, 'Sounds'), exist_ok=True); lines = ['# GUID | file | kind. Written by Art/content.py.']
    for i, n in enumerate(MODELS, 1):
        g = [guid(i, k) for k in range(10)]; info = json.load(open(os.path.join(B, n + '.json')))
        material(os.path.join(OUT, n + '.def'), 'PBRMaterialDefinition', g[1], '4e212478-f98f-4486-9c0f-2dbed6dd6cb4', g[2:5], {'EmissivityMultiplier': GLOW.get(n, 5)})
        lines += [f'{g[1]} | {n}.def | material', f'{g[2]} | {n}_cm.dds | file', f'{g[3]} | {n}_nr.dds | file', f'{g[4]} | {n}_add.dds | file', f'{g[5]} | {n}.vrm | file']
        files = ['_cm.dds', '_nr.dds', '_add.dds', '.anim', '.json']
        if info['glass']:
            material(os.path.join(OUT, n + '_glass.def'), 'PBRTransparentMaterialDefinition', g[6], '86c393cf-5cc6-47f4-9203-b6dbfc9bbad7', g[7:10],
                     {'EmissivityMultiplier': 0, 'SpecularBaseColor': {'PackedValue': 4294967295}, 'FresnelTightness': 0.001})
            lines += [f'{g[6]} | {n}_glass.def | glass', f'{g[7]} | {n}_glass_cm.dds | file', f'{g[8]} | {n}_glass_nr.dds | file', f'{g[9]} | {n}_glass_add.dds | file']
            files += ['_glass_cm.dds', '_glass_nr.dds', '_glass_add.dds']
        for s in files: shutil.copyfile(os.path.join(B, n + s), os.path.join(OUT, n + s))
    # (what moves of the relay, drawn over the block of that name: Art/blocks.ps1 makes it)
    lines.append(f"{guid(MODELS.index('Relay') + 1, 10)} | RelayLights.vrm | file")
    # (and the blinking lights of the Side Contracts terminal, over its block)
    lines.append(f"{guid(MODELS.index('Desk') + 1, 10)} | DeskLights.vrm | file")
    # (the contract's picture in the "Side Contracts" tab: Art/banner.py makes it)
    if os.path.exists(os.path.join(OUT, 'Station1Banner.png')): lines.append(f"{guid(MODELS.index('Desk') + 1, 11)} | Station1Banner.png | file")
    open(os.path.join(OUT, 'manifest.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n')
    missing = []
    for name, src in SOUNDS.items():
        p = os.path.join(A, src)
        if os.path.exists(p): shutil.copyfile(p, os.path.join(OUT, 'Sounds', name + os.path.splitext(src)[1]))
        else: missing.append(src)
    if scratch:
        for f in glob.glob(os.path.join(scratch, 'bird', 'cues', '*.wav')) + glob.glob(os.path.join(scratch, 'bird', 'mixes', '*.wav')):
            shutil.copyfile(f, os.path.join(OUT, 'Sounds', 'bird_' + os.path.basename(f).lower()))
        for f in glob.glob(os.path.join(scratch, 'mount', 'mount-audio', '*.wav')):
            shutil.copyfile(f, os.path.join(OUT, 'Sounds', 'mare_' + os.path.basename(f).lower()))
    # The author's own recordings take the place of the kit's shriek and hop.
    # The shriek of a Skrillhop that a trap's field has touched.
    if os.path.exists(os.path.join(A, 'birdaudio', 'unshriek.wav')): shutil.copyfile(os.path.join(A, 'birdaudio', 'unshriek.wav'), os.path.join(OUT, 'Sounds', 'bird_unshriek.wav'))
    else: missing.append('birdaudio/unshriek.wav')
    for name, src in (('bird_shriek', 'an_eerie_screetch_fr_#2-1798769311179.mp3'), ('bird_hop', 'One_thump_of_a_one-l_#2-1798769392568.mp3')):
        if os.path.exists(os.path.join(A, src)):
            shutil.copyfile(os.path.join(A, src), os.path.join(OUT, 'Sounds', name + '.mp3'))
            if os.path.exists(os.path.join(OUT, 'Sounds', name + '.wav')): os.remove(os.path.join(OUT, 'Sounds', name + '.wav'))
    print('content done;', len(os.listdir(os.path.join(OUT, 'Sounds'))), 'sounds;', 'missing: ' + ', '.join(missing) if missing else 'none missing')
