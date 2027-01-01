"""Writes the definitions of the plugin's own blocks into Content/Kemik, each a copy of one of the stock passenger
seat's, and lists them in blocks.txt for Game/Content.cs. Usage: blockdefs.py <Content/Kemik folder>

Three blocks, each one box that is never drawn, none in the building menu:
  Windmare Saddle   the seat a saddled Windmare carries: the game's own "sit down" works on it (the area of the saddle)
  Windmare Body     the same box without a place to get in, for Windmares that carry no saddle
  Containment Body  a box of the containment vessel's size, so that nobody walks through one
The GUIDs are part of saved games: never change them."""
import json, os, sys

OUT = sys.argv[1]
V = {"Game2": "4.1.1.51", "System.Runtime": "1.0.0.0", "VRage": "4.1.1.51"}
BLOCKS, MENU = "Game2:Keen.Game2.Simulation.WorldObjects.CubeBlocks.", "Game2:Keen.Game2.Simulation.StreamedUI.Categories."
PREFAB, COMPOSITE = "VRage:Keen.VRage.Core.Game.Definitions.PrefabDefinitionObjectBuilder", "VRage:Keen.VRage.DCS.Definitions.EntityCompositeDefinitionObjectBuilder"
# the stock passenger seat (Content/Blocks/Seat)
SEAT_BINDING, SEAT_SERVER, SEAT_CLIENT = "310ff4f9-6f4f-4e87-a8d8-8bc39a74fa57", "1df65476-693e-4cfe-87cf-563cab9bad2b", "cff45eec-20db-4f4a-9683-77b96bbb69d1"
SEAT_SERVER_COMP, SEAT_CLIENT_COMP = "45fedc87-d06c-4499-bc06-05a7864a8343", "4a1a3ea8-1da8-4232-813e-755548575108"
SEAT_MODEL, SEAT_BLOCK, SEAT_ICON = "96b0ffdc-3e90-4398-9bc0-443ddb7d94cb", "e6834e70-473b-44ea-9cfa-70f163b94f7d", "7216f233-b816-41f3-8e44-97d8c1573f51"
DUMMY_SEAT, DUMMY_HEAD, DUMMY_ENTER = "8e581544-8c74-4c85-be9f-5e175f2792c1", "2f0f6710-3dc2-4ecb-bcc6-0719ad23bd07", "2193fd9c-28c1-4e86-b5c3-e4c695ecefe4"
# the keys of the seat's parts
OWNER, CHILD, RENDER, MODEL, BREAKABLE, POWERABLE, EFFECTS, AUDIO, DECALS = (
    "b7bf405c-71aa-46a1-a5ec-4c690f2ab7e3", "e58b8f69-45da-40d4-82b0-f1a82564a53a", "a1687822-b4c2-4bcb-961e-3e44fae3221d",
    "d358358e-30b3-484a-b8b8-2e5568c7298b", "bc5652a0-1296-4040-adc3-a2b9c35d5afc", "4f2bc5f9-6a6d-4347-a1eb-5937cbce6727",
    "72e2ef60-d699-48a2-9959-4e246eecdacc", "24f8dfe2-6b3f-4764-a9db-6e4383dcae5d", "30a7eb7b-1873-479a-b7d8-fe5db6a0567e")
SEAT, PERMISSIONS, AREA, HURTS, COCKPIT = ("43efa952-810d-4e80-8733-038c52f5b6f7", "d4531daa-ded8-4fdb-bff4-fa6d2d7bdf1f", "d674ade3-606d-41ca-89ef-40e59cd6d2f9",
                                           "f0a68078-f688-497e-89bf-6817c6a72f49", "2b13cd17-f602-4e97-a751-56535ea70544")
LOOK, SEAT_EFFECTS, CONTROLS = "2f333209-afef-4b04-8306-13422e6e60fb", "a0032ab6-7283-4625-94f8-4cd93c232e83", "1cb18d72-4381-42a0-8cc1-9f19cabf1152"
DUMMIES = ["ff62880b-37b8-4124-97ac-80f58d8570e8", "b26dc00a-e47d-454c-82c9-ae171423a7d8", "d7a1e6c8-adc6-4f15-8e5f-62a6d2201f8e", "ab857d9a-8363-412b-b4d4-0df29871d179", "01ae56e8-5336-41be-8bdb-b3c10c3de868"]
# The box has no pieces to break into, so the "breakable" part goes (as in the stock 25 cm Sensor), and with it the
# part that hurts the rider when the seat is damaged.
SERVER_KEYS = [OWNER, CHILD, MODEL, POWERABLE, SEAT, PERMISSIONS, AREA, COCKPIT]
CLIENT_KEYS = [OWNER, CHILD, RENDER, MODEL, EFFECTS, AUDIO, POWERABLE, LOOK, SEAT_EFFECTS, CONTROLS, COCKPIT]
CLIENT_PREFAB_KEYS = [OWNER, CHILD, RENDER, MODEL, POWERABLE, EFFECTS, AUDIO, DECALS, LOOK, SEAT_EFFECTS, CONTROLS, COCKPIT]
BREAKABLE_TAGS = ["IBlockPhysicsColliderProvider", "PhysicsColliderProvider", "IMountPointModifier", "IIntegrityModifier", "BreakableBlockComponent"]

manifest = []
ours = lambda n: "b3e51f70-6a2c-4c1d-8e0f-5d94a7c3%04x" % n
key = lambda n: "b3e51f70-6a2c-4c1d-8e0f-5d94a7c4%04x" % n
ref = lambda g: "{G}" + g
delta = lambda keys, changed, removed: {"$DeltaEncoded": True, "Keys": keys, "Changed": changed, "Removed": removed}
update = lambda i, v: {"Kind": "Update", "Index": i, "Value": v}
xyz = lambda x, y, z: {"X": x, "Y": y, "Z": z}


def write(guid, file, type_, value, origin):
    with open(os.path.join(OUT, file), "w", encoding="utf-8", newline="\n") as f:
        json.dump({"$Bundles": V, "$Type": type_, "$Value": {"Guid": guid, **value}}, f, indent=2)
    manifest.append((guid, file, origin))


def dummy(name, type_, at, scale, section):
    return {"Name": name, "Transform": {"Transform": {"Position": at, "Orientation": {"X": 0, "Y": 0, "Z": 0, "W": 1}}, "EulerHint": xyz(0, 0, 0)},
            "Scale": scale, "Type": type_, "SupportingFracture": None, "HighlightSection": {"Id": section} if section else None}


KIND, BOX, VESSEL_BOX, TOUGH, SEAT_RULES = ours(1), ours(0x10), ours(0x11), ours(0x20), ours(0x21)
# Nothing hurts the box: its health is out of reach of any crash, shot or blast, it doesn't deform and it is never
# destroyed. (A hurt seat puts its rider out, and a destroyed one goes up in an explosion.) And the seat takes a rider
# whatever state the game thinks the box is in.
STOCK_FRAGILITY, STOCK_SEAT_RULES = "ae20d24e-432d-43cf-b443-43f3029c7e57", "ed490151-d0bd-482e-b5d8-d942fe467f4f"
none = {"FlatDamageReduction": 1000000, "DamageMultiplier": 0}
write(TOUGH, "Kemik_Fragility.def", BLOCKS + "CubeBlockFragilityDefinitionObjectBuilder", {"MaxHPMassMultiplier": 1000000, "ProjectileDamage": none, "ExplosionDamage": none}, STOCK_FRAGILITY)
write(SEAT_RULES, "Kemik_SeatComponentDefinition.def", BLOCKS + "Pilotable.SeatComponentDefinitionObjectBuilder", {"RequireFunctional": False}, STOCK_SEAT_RULES)
PART = "PaintedMetalColorable"     # the box's one mesh part, by its material's name in blocks.py
hidden = lambda n: {"Key": key(n), "Value": {"MeshPart": PART, "ShowPart": False, "SetMaterial": None, "ResetToSkinMaterial": False, "ApplyOnlyWhenDamaged": False}}
# Where the rider sits is the stock seat's own place, so the rider sits in it as in that seat. The place to get in is the
# saddle: 1.2 m wide, from the stirrups' straps to a little over the pommel, 0.9 m long.
sit = [update(2, dummy("Seat", DUMMY_SEAT, xyz(0.125, 0.24, -0.216), xyz(0.4, 0.4, 0.4), "Seat")),
       update(3, dummy("Head", DUMMY_HEAD, xyz(0.075, 0.585, 0.15), xyz(0.1, 0.1, 0.1), None))]
enter = update(4, dummy("Enter", DUMMY_ENTER, xyz(0.125, -0.2, 0.18), xyz(1.2, 1.1, 0.9), "Seat"))

for base, stem, title, dummies, box in ((0x100, "KemikSaddle", "Windmare Saddle", delta(DUMMIES, sit + [enter], []), BOX),
                                        (0x200, "KemikBody", "Windmare Body", delta(DUMMIES[:4], sit, [DUMMIES[4]]), BOX),
                                        (0x300, "KemikVessel", "Containment Body", delta(DUMMIES[:4], sit, [DUMMIES[4]]), VESSEL_BOX)):
    binding, server, client, server_comp, client_comp, model, block = (ours(base + i) for i in range(1, 8))
    tags = {"$DeltaEncoded": True, "RemovedKeys": BREAKABLE_TAGS + ["SeatPilotTakesBlockDamageComponent"], "ModifiedKeys": [{"$Key": "IBoundsProvider", "$Value": POWERABLE}]}
    client_tags = {"$DeltaEncoded": True, "RemovedKeys": BREAKABLE_TAGS, "ModifiedKeys": [{"$Key": "IBoundsProvider", "$Value": POWERABLE}]}
    write(binding, f"{stem}.def", "VRage:Keen.VRage.Multiplayer.Data.PrefabBindingDefinitionObjectBuilder", {"ServerComposite": server_comp, "ClientPrefab": client}, SEAT_BINDING)
    write(server, f"{stem}_Server.def", PREFAB, {"_entity": {"Definition": server_comp, "ObjectBuilders": delta(SERVER_KEYS, [], [BREAKABLE, HURTS])}}, SEAT_SERVER)
    write(client, f"{stem}_Client.def", PREFAB, {"_entity": {"Definition": client_comp, "ObjectBuilders": delta(CLIENT_PREFAB_KEYS, [], [BREAKABLE])}}, SEAT_CLIENT)
    write(server_comp, f"{stem}_ServerComposition.def", COMPOSITE, {"TagSlots": tags,
          "Components": delta(SERVER_KEYS, [update(2, {"Definition": model}), update(3, {"Definition": block}), update(4, {"Definition": SEAT_RULES})], [BREAKABLE, HURTS])}, SEAT_SERVER_COMP)
    write(client_comp, f"{stem}_ClientComposition.def", COMPOSITE, {"TagSlots": client_tags,
          "Components": delta(CLIENT_KEYS, [update(3, {"Definition": model}), update(6, {"Definition": block})], [BREAKABLE])}, SEAT_CLIENT_COMP)
    stage = lambda n, ratio: {"Key": key(base + n), "Value": {"BuildRatioLowerBound": ratio, "Model": ref(box), "PartChanges": {"_data": [hidden(base + 0x10 + n)]}}}
    write(model, f"{stem}_BlockModelDefinition.def", BLOCKS + "Models.BlockModelComponentDefinitionObjectBuilder", {
          "Model": ref(box), "Dummies": dummies, "FractureModel": ref(box), "DamagedModel": ref(box), "BuildProgressModels": [stage(0, 0), stage(1, 1)]}, SEAT_MODEL)
    write(block, f"{stem}_BlockDefinition.def", BLOCKS + "PowerableBlockDefinitionObjectBuilder", {"UIData": {"Name": title, "Icon": ref(SEAT_ICON)}, "BlockKind": KIND,
          "Fragility": TOUGH, "DeformationResistance": 1.0, "DestructionThreshold": 0.0}, SEAT_BLOCK)

write(KIND, "Kemik_BlockKindDefinition.def", MENU + "BlockKindDefinitionObjectBuilder",
      {"Name": "Windmare Saddle", "Description": "Part of a Windmare. Not for building.", "OrderingPriority": 0, "BlockGroups": []}, "kind")
manifest.append((BOX, "KemikWindmareBox.vrm", "file")); manifest.append((VESSEL_BOX, "KemikContainmentBox.vrm", "file"))
with open(os.path.join(OUT, "blocks.txt"), "w", encoding="utf-8", newline="\n") as f:
    f.write("# GUID | file | the stock definition it is a copy of (or kind, file). Written by Art/blockdefs.py.\n")
    f.writelines(" | ".join(m) + "\n" for m in manifest)
print(len(manifest), "block entries")
