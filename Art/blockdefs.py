"""Writes the definitions of the plugin's own blocks into Content/Kemik, each a copy of one of the stock passenger
seat's, and lists them in blocks.txt for Game/Content.cs. Usage: blockdefs.py <Content/Kemik folder>

Three blocks, each one box that is never drawn, none in the building menu:
  Windmare Saddle   the seat a saddled Windmare carries: the game's own "sit down" works on it (the area of the saddle)
  Windmare Body     the same box without a place to get in, for Windmares that carry no saddle
  Containment Body  a box of the containment vessel's size, so that nobody walks through one
And one block the player builds (listed in relay.txt), shaped like the stock powered blocks':
  Synapsis Inhibitor Relay   decorative: 1 m x 1 m, 2 m high, in the menu under Decor > Interior
The GUIDs are part of saved games: never change them."""
import json, math, os, sys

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


def dummy(name, type_, at, scale, section, lean=0.0):
    """lean: degrees it is turned about its own x (a screen that leans back)."""
    half = math.radians(lean) / 2
    turn = {"X": round(math.sin(half), 7), "Y": 0, "Z": 0, "W": round(math.cos(half), 7)} if lean else {"X": 0, "Y": 0, "Z": 0, "W": 1}
    return {"Name": name, "Transform": {"Transform": {"Position": at, "Orientation": turn}, "EulerHint": xyz(lean if lean else 0, 0, 0)},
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

# ---------------------------------------------------------------- the Synapsis Inhibitor Relay
# The templates of the stock "powerable block" (as SE2Jukebox uses them), and the stock things it names.
P_BINDING, P_SERVER, P_CLIENT = "e90997d9-6c5d-4493-ba8b-8bda08151bed", "1fa87190-7256-4125-9fda-29ce92b98f86", "57ffe0a6-678c-4090-afc8-b344b970f474"
P_SERVER_COMP, P_CLIENT_COMP = "d6b1a072-ef93-47fe-836d-165b00dac2dc", "5931874e-15e7-4b21-aee9-68a125b76778"
P_BLOCK, P_MODEL, P_RECIPE = "794c5233-6a1c-4932-b37c-03a0e539d069", "f104e970-bdcc-4a09-892d-8cc96e039998", "eef8dd23-6600-4fc8-bebb-3c50d3d34e37"
ELECTRICITY, EFFICIENCY = "bcded093-f5c0-4997-af3a-a6fbd853ad66", "30e09afc-4437-49fe-aff5-54553d05d3c4"
EFFECTS_OF_CONTROL_PANEL, INTERIOR = "ea688c5e-3d20-4a08-a688-0d726a3554e4", "49ac573a-f00b-4685-b240-eb879c087930"     # Decor > Interior
STANDS_ON_ITS_BASE = "8ce22345-33c1-4eaf-98bf-4d0d687e2b83"      # the O2/H2 generator's way of turning itself when placed: underside down
# (DUMMY_USE_CONTRACTS: System/DummyTypes/UseContracts.def - the game opens its terminal where one of these is used.)
DUMMY_USE_CONTRACTS = "25e5525b-ad06-487f-b585-96c7a550c64e"
DUMMY_PARTICLES, RAW, STILL = "e9f28118-a0cf-4c6c-b6ad-2e0719e6cf5a", "03a61f23-40d5-48bf-9fed-f9df6540fdf3", "28b46a4e-18ee-459f-a3b1-f268e7a20801"
PLATE, CONSTRUCTION, ELECTRONICS, GLASS = (("292eba9e-e5f8-4951-8038-e476a677b584", 35), ("824e331b-a798-479e-9276-5d35dc02df35", 5),
                                           ("3df97616-e714-4ddc-baa6-d8fa2df800ce", 5), ("f882a509-434f-4d05-ad2d-41491f6591b5", 20))    # item, kg each
RECIPE = [(PLATE, 6), (CONSTRUCTION, 8), (ELECTRONICS, 10), (GLASS, 2)]      # in the order they are welded in
TITLE = "Synapsis Inhibitor Relay"
ABOUT = ("A relay of the kind that kept the Kemik Leviathan asleep. This one inhibits nothing: it is for show. "
         "With power (10 W) it hums. It stands on its base: 1 m by 1 m, 2 m high.")
P_SERVER_KEYS = [OWNER, CHILD, MODEL, POWERABLE]
P_CLIENT_KEYS = [OWNER, CHILD, RENDER, MODEL, POWERABLE, EFFECTS, AUDIO, DECALS]
MESH = "KemikRelayBlock"           # the model's one part: the name of its file (Art/VrmBuilder)
manifest = []
insert = lambda i, v: {"Kind": "Insert", "Index": i, "Value": v}
kind, group, binding, server, client, server_comp, client_comp, block, model, recipe, density = (ours(0x400 + i) for i in range(1, 12))
material, whole, icon = ours(0x420), ours(0x440), ours(0x441)
write(binding, "KemikRelay.def", "VRage:Keen.VRage.Multiplayer.Data.PrefabBindingDefinitionObjectBuilder", {"ServerComposite": server_comp, "ClientPrefab": client}, P_BINDING)
# The model has no separate pieces to break into, so the "breakable" part goes, as in the stock 25 cm Sensor.
write(server, "KemikRelay_Server.def", PREFAB, {"_entity": {"Definition": server_comp, "ObjectBuilders": delta(P_SERVER_KEYS, [], [BREAKABLE])}}, P_SERVER)
write(client, "KemikRelay_Client.def", PREFAB, {"_entity": {"Definition": client_comp, "ObjectBuilders": delta(P_CLIENT_KEYS, [], [BREAKABLE])}}, P_CLIENT)
tags = {"$DeltaEncoded": True, "RemovedKeys": BREAKABLE_TAGS, "ModifiedKeys": [{"$Key": "IBoundsProvider", "$Value": POWERABLE}]}
write(server_comp, "KemikRelay_ServerComposition.def", COMPOSITE, {"TagSlots": tags,
      "Components": delta(P_SERVER_KEYS, [update(2, {"Definition": model}), update(3, {"Definition": block})], [BREAKABLE])}, P_SERVER_COMP)
write(client_comp, "KemikRelay_ClientComposition.def", COMPOSITE, {"TagSlots": tags,
      "Components": delta(P_CLIENT_KEYS, [update(3, {"Definition": model}), update(4, {"Definition": block}), update(5, {"Definition": EFFECTS_OF_CONTROL_PANEL})], [BREAKABLE])}, P_CLIENT_COMP)
# The game multiplies a recipe by block mass / recipe mass, rounded but at least 1. The amounts are only right if that
# comes to 1, so the block weighs what goes into it, by the game's own formula for the mass.
cells = 4 * 4 * 8
weight = sum(kg * n for (_, kg), n in RECIPE)
curve = round((weight - 5) / (math.sqrt(cells) * math.log10(cells)), 3)
write(density, "KemikRelay_DensityDefinition.def", BLOCKS + "CubeBlockDensityDefinitionObjectBuilder", {"MassCurveModifier": curve}, "density")
write(block, "KemikRelay_PowerableBlockDefinition.def", BLOCKS + "PowerableBlockDefinitionObjectBuilder", {
      "UIData": {"Name": TITLE, "Icon": ref(icon)}, "PlacerDefinition": STANDS_ON_ITS_BASE, "MountPointGeneratorSettings": {"Directions": "Down"},
      "Density": density, "Recipe": recipe, "RecipeEfficiency": EFFICIENCY, "BlockKind": kind, "PCU": 10,
      "ConsumedResource": {"Type": ELECTRICITY, "Amount": 0.01}}, P_BLOCK)
part = lambda n, show, look: {"Key": key(n), "Value": {"MeshPart": MESH, "ShowPart": show, "SetMaterial": look, "ResetToSkinMaterial": False, "ApplyOnlyWhenDamaged": False}}
step = lambda n, ratio, parts: {"Key": key(n), "Value": {"BuildRatioLowerBound": ratio, "Model": ref(whole), "PartChanges": {"_data": parts}}}
write(model, "KemikRelay_BlockModelDefinition.def", BLOCKS + "Models.BlockModelComponentDefinitionObjectBuilder", {
      "Model": ref(whole),
      "Dummies": delta([key(0x460)], [insert(0, dummy("ParticleEffects", DUMMY_PARTICLES, xyz(0.125, 0.125, 0.125), xyz(1, 1, 1), None))], []),
      "FractureModel": ref(whole), "DamagedModel": ref(whole),
      # in raw metal while it is being welded, then as it is
      "BuildProgressModels": [step(0x410, 0, [part(0x418, True, RAW)]), step(0x411, 0.6, [])]}, P_MODEL)
items = lambda n, l: [{"Key": key(n + i), "Value": {"Item": item, "Amount": amount}} for i, ((item, _), amount) in enumerate(l)]
write(recipe, "KemikRelay_CubeBlockRecipeDefinition.def", BLOCKS + "CubeBlockRecipeDefinitionObjectBuilder", {"CriticalItems": items(0x440, RECIPE), "OptionalItems": []}, P_RECIPE)
write(kind, "KemikRelay_BlockKindDefinition.def", MENU + "BlockKindDefinitionObjectBuilder",
      {"Name": TITLE, "Description": ABOUT, "OrderingPriority": 0, "BlockGroups": [{"Key": key(0x450), "Value": group}]}, "kind")
write(group, "KemikRelay_BlockGroupDefinition.def", MENU + "BlockGroupDefinitionObjectBuilder",
      {"Name": TITLE, "Order": 60, "Subcategories": [{"Key": key(0x451), "Value": INTERIOR}], "BlockKinds": []}, "group")
# The animated model's textures (Art/content.py: the tenth model), drawn as a model without bones is.
tex = lambda k: ref("b3e51f70-6a2c-4c1d-8e0f-5d94a7c210%02d" % k)
write(material, "KemikRelay_Material.def", "VRage:Keen.VRage.Core.Render.Materials.Templates.PBRMaterialDefinitionObjectBuilder", {
      "DefaultState": STILL, "PinTextures": False, "CustomTexelDensity": None, "ColorMetalTexture": tex(2), "NormalRoughnessTexture": tex(3), "ExtensionsTexture": tex(4),
      "EmissivityMultiplier": 8}, "material")
manifest.append((whole, MESH + ".vrm", "file")); manifest.append((icon, "RelayIcon.png", "file"))
with open(os.path.join(OUT, "relay.txt"), "w", encoding="utf-8", newline="\n") as f:
    f.write("# GUID | file | the stock definition it is a copy of (or kind, group, density, material, file). Written by Art/blockdefs.py.\n")
    f.writelines(" | ".join(m) + "\n" for m in manifest)
print(len(manifest), f"relay entries; {weight} kg of parts, mass curve {curve}")

# ---------------------------------------------------------------- the Side Contracts terminal
# Where the plugin's contracts are offered: a block of its own, put up by the plugin (Game/Desks.cs) and in no menu.
# Made as the relay is, of the stock "powerable block"; its box is 1 m wide, 1.75 m high, 0.5 m deep (the author's
# kiosk in it: 0.69 m wide, 1.5 m high, 0.53 m deep); nothing harms it.
DESK_TITLE = "Side Contracts Terminal"
DESK_ABOUT = "Contracts that are not on the station's own board are offered here. Not for building."
DESK_MESH = "KemikDeskBlock"
# The author's model, measured by Art/kiosk.py about the middle of its foot: the display, and the box it collides with.
KIOSK = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build", "Kiosk.json")))
FOOT = (0.125, -0.875, 0.125)                 # the middle of the model's foot in the block (Art/blocks.ps1: the box it stands in)
BOX_FRONT = -0.125                            # the front of the block's box
_d = KIOSK["display"]; _mid = [_d["middle"][i] + FOOT[i] for i in range(3)]
_half = _d["height"] / 2 * math.cos(math.radians(_d["lean"]))
_low, _high = _mid[1] - _half - 0.03, _mid[1] + _half + 0.17
_front, _back = min(BOX_FRONT, KIOSK["collider"]["lo"][2] + FOOT[2]) - 0.05, _mid[2] + 0.03
USE_AT = (round(_mid[0], 4), round((_low + _high) / 2, 4), round((_front + _back) / 2, 4))
USE_SIZE = (round(_d["width"] + 0.06, 4), round(_high - _low, 4), round(_back - _front, 4))
manifest = []
kind, binding, server, client, server_comp, client_comp, block, model, recipe, density = (ours(0x500 + i) for i in range(1, 11))
material, whole = ours(0x520), ours(0x540)
write(binding, "KemikDesk.def", "VRage:Keen.VRage.Multiplayer.Data.PrefabBindingDefinitionObjectBuilder", {"ServerComposite": server_comp, "ClientPrefab": client}, P_BINDING)
write(server, "KemikDesk_Server.def", PREFAB, {"_entity": {"Definition": server_comp, "ObjectBuilders": delta(P_SERVER_KEYS, [], [BREAKABLE])}}, P_SERVER)
write(client, "KemikDesk_Client.def", PREFAB, {"_entity": {"Definition": client_comp, "ObjectBuilders": delta(P_CLIENT_KEYS, [], [BREAKABLE])}}, P_CLIENT)
write(server_comp, "KemikDesk_ServerComposition.def", COMPOSITE, {"TagSlots": tags,
      "Components": delta(P_SERVER_KEYS, [update(2, {"Definition": model}), update(3, {"Definition": block})], [BREAKABLE])}, P_SERVER_COMP)
write(client_comp, "KemikDesk_ClientComposition.def", COMPOSITE, {"TagSlots": tags,
      "Components": delta(P_CLIENT_KEYS, [update(3, {"Definition": model}), update(4, {"Definition": block}), update(5, {"Definition": EFFECTS_OF_CONTROL_PANEL})], [BREAKABLE])}, P_CLIENT_COMP)
cells = 4 * 7 * 2
curve = round((weight - 5) / (math.sqrt(cells) * math.log10(cells)), 3)
write(density, "KemikDesk_DensityDefinition.def", BLOCKS + "CubeBlockDensityDefinitionObjectBuilder", {"MassCurveModifier": curve}, "density")
write(block, "KemikDesk_PowerableBlockDefinition.def", BLOCKS + "PowerableBlockDefinitionObjectBuilder", {
      "UIData": {"Name": DESK_TITLE, "Icon": ref(icon)}, "PlacerDefinition": STANDS_ON_ITS_BASE, "MountPointGeneratorSettings": {"Directions": "Down"},
      "Density": density, "Recipe": recipe, "RecipeEfficiency": EFFICIENCY, "BlockKind": kind, "PCU": 1,
      "Fragility": TOUGH, "DeformationResistance": 1.0, "DestructionThreshold": 0.0,
      "ConsumedResource": {"Type": ELECTRICITY, "Amount": 0.001}}, P_BLOCK)
part = lambda n, show, look: {"Key": key(n), "Value": {"MeshPart": DESK_MESH, "ShowPart": show, "SetMaterial": look, "ResetToSkinMaterial": False, "ApplyOnlyWhenDamaged": False}}
write(model, "KemikDesk_BlockModelDefinition.def", BLOCKS + "Models.BlockModelComponentDefinitionObjectBuilder", {
      "Model": ref(whole),
      # Where it is used: a window around its display, of the game's own "use a contracts terminal" kind (as the stock
      # contract block's screens are), which opens the terminal with the game's own key. The game looks for such a
      # window along the player's line of sight only as far as where that line meets the block's own box - and the
      # display is set back a hand's breadth and more behind the front of that box. So the window is a box of its
      # own: from the front of the block's box back to the glass, as wide as the display, and reaching above it as
      # far as a line of sight from eye height at the glass crosses the box's front (in the block's measure: x to
      # the right, y up, z away from whoever reads it). What the game lights up while that window is looked at is
      # the section "Display" of the block's mesh (Art/blocks.ps1 cuts it out: the display's glass) - without a
      # section it lights up the whole terminal.
      "Dummies": delta([key(0x560), key(0x561)], [insert(0, dummy("ParticleEffects", DUMMY_PARTICLES, xyz(0.125, 0.0, 0.125), xyz(1, 1, 1), None)),
                                                  insert(1, dummy("Terminal01", DUMMY_USE_CONTRACTS, xyz(*USE_AT), xyz(*USE_SIZE), "Display"))], []),
      "FractureModel": ref(whole), "DamagedModel": ref(whole),
      "BuildProgressModels": [step(0x510, 0, [part(0x518, True, RAW)]), step(0x511, 0.6, [])]}, P_MODEL)
write(recipe, "KemikDesk_CubeBlockRecipeDefinition.def", BLOCKS + "CubeBlockRecipeDefinitionObjectBuilder", {"CriticalItems": items(0x540, RECIPE), "OptionalItems": []}, P_RECIPE)
write(kind, "KemikDesk_BlockKindDefinition.def", MENU + "BlockKindDefinitionObjectBuilder",
      {"Name": DESK_TITLE, "Description": DESK_ABOUT, "OrderingPriority": 0, "BlockGroups": []}, "kind")
# Its textures: Art/content.py's eleventh model.
tex = lambda k: ref("b3e51f70-6a2c-4c1d-8e0f-5d94a7c211%02d" % k)
write(material, "KemikDesk_Material.def", "VRage:Keen.VRage.Core.Render.Materials.Templates.PBRMaterialDefinitionObjectBuilder", {
      "DefaultState": STILL, "PinTextures": False, "CustomTexelDensity": None, "ColorMetalTexture": tex(2), "NormalRoughnessTexture": tex(3), "ExtensionsTexture": tex(4),
      "EmissivityMultiplier": 6}, "material")
manifest.append((whole, DESK_MESH + ".vrm", "file"))
with open(os.path.join(OUT, "desk.txt"), "w", encoding="utf-8", newline="\n") as f:
    f.write("# GUID | file | the stock definition it is a copy of (or kind, density, material, file). Written by Art/blockdefs.py.\n")
    f.writelines(" | ".join(m) + "\n" for m in manifest)
print(len(manifest), f"terminal entries; mass curve {curve}; used at {USE_AT}, window {USE_SIZE}")
