"""Writes the definitions of the contract's datapads into Content/Kemik and lists them, with the pictures of the
first station's screen, in pads.txt for Game/Content.cs.
Usage: paddefs.py <Content/Kemik folder>

Each datapad is an item of its own (the game keeps what was read by the item's kind): a copy of the game's base
datapad with its own name, sender, subject and text. Those are keys here; the words are in Lore.cs, which gives
them to the game under these keys. The order is Lore.Pads' order. The GUIDs are part of saved games: never change them."""
import json, os, sys

OUT = sys.argv[1]
V = {"Game2": "4.1.1.51", "System.Runtime": "1.0.0.0", "VRage": "4.1.1.51"}
BASE = "879dee46-3e17-449a-a7fb-3eeb0864077a"        # Content/Items/Datapads/System/DatapadBase.def
PADS = 8
PICTURES = ['Tricheliped', 'Vorathorn', 'Windmare', 'Skrillhop', 'Glimmerwing']
lines = ['# GUID | file | what it is: a copy of that stock definition, or a file. Written by Art/paddefs.py.']
for i in range(1, PADS + 1):
    # (...c608xx are the pictures of the first station's screen, below: the eighth datapad and those after it are
    # one further on. The eighth once had the first picture's GUID: the screen was given a datapad to draw and the
    # game stopped.)
    g, k = f'b3e51f70-6a2c-4c1d-8e0f-5d94a7c6{i if i < 8 else i + 1:02d}01', f'AnimalsOfKemik_Pad{i}'
    d = {"$Bundles": V, "$Type": "Game2:Keen.Game2.Simulation.WorldObjects.Datapads.DatapadDefinitionObjectBuilder",
         "$Value": {"Guid": g, "DisplayName": k + "Name", "Description": k + "Subject", "Sender": k + "From", "Recipient": "AnimalsOfKemik_PadTo",
                    "Date": "AnimalsOfKemik_PadDate", "Title": k + "Subject", "Subject": k + "Subject", "Content": k + "Text"}}
    json.dump(d, open(os.path.join(OUT, f'KemikPad{i}.def'), 'w', newline='\n'), indent=2)
    lines.append(f'{g} | KemikPad{i}.def | {BASE}')
for i, n in enumerate(PICTURES, 1):
    if not os.path.exists(os.path.join(OUT, n + 'Pic.dds')): sys.exit(f'{n}Pic.dds is missing: run pictures.ps1 first')
    lines.append(f'b3e51f70-6a2c-4c1d-8e0f-5d94a7c608{i:02d} | {n}Pic.dds | file')
ids = [l.split(' | ')[0] for l in lines[1:]]
if len(set(ids)) != len(ids): sys.exit('two entries of pads.txt have one GUID: ' + ', '.join(sorted({g for g in ids if ids.count(g) > 1})))
open(os.path.join(OUT, 'pads.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n')
print(len(lines) - 1, 'pad entries')
