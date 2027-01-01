"""Writes the definitions of the three items into Content/Kemik and lists them in items.txt for Game/Content.cs.
Usage: itemdefs.py <Content/Kemik folder>

  Animal Trap         thrown as the game's frag grenade is: held in the hand, hold the button to see where it lands
  Animal Containment  the same with a throw so short that it needs no line: it unfolds a few steps ahead
  Windmare Saddle     held in both hands; the "throw" puts it on the Windmare before you

Each is an item, a Gear Forge recipe, what lies on the ground when it is dropped, and a hand tool built from the frag
grenade's parts. What a definition is, is said in items.txt:
  <stock GUID>           a copy of that stock definition: only what the file names differs
  like <stock GUID>      a definition of its own, of the same kind as that stock one
  override <stock GUID>  changes that stock definition: only what the file names
  file                   a model or a picture
The GUIDs are part of saved games: never change them."""
import json, os, sys

OUT = sys.argv[1]
V = {"Game2": "4.1.1.51", "System.Runtime": "1.0.0.0", "VRage": "4.1.1.51"}
# the frag grenade (Content/CharacterTools/Grenades/Frag): the hand tool
TOOL_BINDING, TOOL_SERVER, TOOL_SERVER_COMP = "71f36aa5-9055-4cfa-80c2-ef6f02385f15", "0cfb4e77-fb98-4471-9586-51479ab4c09f", "e045836d-89fc-4d4c-90fd-0010975fa4f1"
TOOL_CLIENT, TOOL_CLIENT_COMP, TOOL_DEF = "ad5aa4ab-389d-4bd3-9b79-8724fa4584be", "cbf1be20-3eaf-4845-a5c1-0cdf2f302921", "fb42cb9d-ffb9-49d8-ad28-079f05707828"
HAND_MODEL, THROW, ARC, TILE = "299f0473-21f3-4614-beb6-6a757c148167", "23ffc668-9ecd-4e6a-938e-cc75f6afac3c", "1ac7f435-f2e2-44ba-8838-dd0f0d0bb350", "04900943-849e-4e2f-997c-81dabf556ff8"
HAND_PLACE = "0534f745-887c-4850-8aea-a908d9d80347"     # where a tool's model is: on a bone of the right hand
TILE_GROUP = ("e4fe32d5-02f0-439b-80ac-5400a956684e", "2728efb4-4fc8-47f3-bf90-d371184c6d02")
FLIGHT_LAYERS, FLIGHT_GRAVITY = "213cc53c-f727-43f7-81a9-bb5f33ee99bb", "c575aff2-f829-47d2-8315-c81029239ccf"
ARC_LINE, ARC_DECAL = "8da30219-22f4-40bf-8ec9-05375316b5d6", "38777b47-4d86-475d-b189-00747295367b"
SERVER_KEYS = ["b7bf405c-71aa-46a1-a5ec-4c690f2ab7e3", "e58b8f69-45da-40d4-82b0-f1a82564a53a", "be2b328c-0a5a-4484-bf0d-49412e9bd6f7", "5151e5fe-b622-40c5-b803-a4da31dea311",
               "85191662-140a-42e5-9730-897bc808b284", "81b27ff9-97c2-4b66-be51-6970992ac056", "8d8e6b69-205c-4612-a0c6-1b0a38d74fca", "d7193483-f1ab-4f78-a6db-d8cabdf5695f",
               "cd021536-e8d5-40c3-af12-b8e3a30d4c0c"]                       # 2 the tool, 3 its model, 7 the throw
CLIENT_KEYS = SERVER_KEYS[:4] + ["94c96e33-a11e-47ac-8ef0-37bd6e086983", "27680c0e-4e33-4aab-8f2d-d24829e20b32", "bd976f34-697f-41b6-9f6f-19e4bf42b65b", "1693e3c3-32f0-4720-89db-b71b0a989a89",
                                 "85191662-140a-42e5-9730-897bc808b284", "81b27ff9-97c2-4b66-be51-6970992ac056", "8a9f4258-6012-4fab-9c25-f7c0adfbaa0b", "8d8e6b69-205c-4612-a0c6-1b0a38d74fca",
                                 "87746556-e2ce-4a42-aa5a-137ebef7e36a", "0da37e30-b2f2-44c8-9a6d-2c8f835b2cb5", "451c9382-de8f-4db6-80a8-b4ea715f9a90", "bf27e286-8e79-42b8-92bd-27de6fc46fd1"]   # 14 the line
# the frag grenade lying on the ground or flying
ITEM, RECIPE, LAID_BINDING, LAID_SERVER, LAID_SERVER_COMP = ("f6bdfed0-e151-494a-9153-5061fd934ff8", "c4c9a667-1e4c-4a80-bf50-0928352631d7", "216e56fe-6609-4755-92dc-4bd3925c97a5",
                                                             "f71483d1-7d25-4d6f-b623-0cfd9c24e867", "2140e55c-8ce1-4be8-8a94-3ae290ac3c35")
LAID_CLIENT, LAID_CLIENT_COMP, LAID_MODEL = "6e0a20ad-ab56-4c5d-a11b-6f55f20e34d5", "f3c7f0d4-bd45-478a-b041-dd1f589545de", "3518bd5f-f262-4527-bd04-e7cdaa7904a8"
LAID_KEYS = ["7faa09a6-04a8-42ab-85f1-372e57f1bac8", "91d8d732-7656-4862-9fdc-2a8f7988e922", "d6e8eaa7-e500-495d-b507-9707dec46989", "da3bc10e-f394-4cf7-b0b6-b45bb8526c61",
             "8f75f9c3-b08e-40a8-8dc4-03c3d198f0dc", "d234cd5c-8251-4465-8d8c-376657a838e2", "a40e2e6b-9423-4c5c-85ab-fa879edcb652", "dd892cbb-a9cf-4394-b5c8-5e4b5f1b7666"]   # 0 the model, 6 the fuse
BLAST, SHRAPNEL = "5409abb5-53b3-4062-9b3d-9da234f9b984", "b394e5bb-a71f-4038-aea5-dfb7f7fe7c81"     # the parts of a grenade that ours must not have
LAID_CLIENT_KEYS = ["7faa09a6-04a8-42ab-85f1-372e57f1bac8", "91d8d732-7656-4862-9fdc-2a8f7988e922", "7e73fdd1-65b4-49d1-960e-36b0b8b38045", "dd541262-be73-4114-a0ee-a7bc2ec92a45",
                    "d6e8eaa7-e500-495d-b507-9707dec46989", "8f75f9c3-b08e-40a8-8dc4-03c3d198f0dc", "032b036e-6a83-4d2d-976f-ded80ad033ac", "fbb9886d-c59e-445a-86f8-7052b9730d0d",
                    "447b4de4-d1d0-4399-913f-20d6012140a3", "92aabfde-f0a6-44f5-a9ee-d8ed75f1c646"]
# the rifle lying on the ground (Content/CharacterTools/Rifle/Items): the plainest dropped thing, nothing but a model
RIFLE_BINDING, RIFLE_SERVER, RIFLE_SERVER_COMP = "d161a667-25bb-4058-a7cd-391ed659d0f9", "151ad1c3-e0d8-4346-833c-91234cf09dc5", "9c9e2bf4-7d66-40e0-ac09-8fbbeac31c15"
RIFLE_CLIENT, RIFLE_CLIENT_COMP = "86a4ef9c-5b6a-443e-aaad-bc4ebf977363", "d72fc3a7-ceff-4a0e-843c-0fc25b8ea415"
RIFLE_KEYS, RIFLE_CLIENT_KEYS = LAID_KEYS[:5], LAID_CLIENT_KEYS[:6]
# the tables a new item has to be in
TOOLS, LAID_TABLE = "e4de8d3f-b37e-4427-8fff-0e13a28ff3b7", "f26ed8fd-6e7c-48ee-84ed-1d978040ae54"
FORGE, FORGE_OUT, FORGE_TOOLS_TAB, FORGE_TOOLS = "eef494a8-77e2-4bd9-874d-f61089a6a7a5", "e5ae1e13-4966-4d98-a0bb-4bf891c6dc86", "17c8957f-5fbd-4f8b-bb54-e9b66e4992a7", "dcbbb116-e49f-4505-b6f2-f59c7cdd3b62"
# what the Gear Forge takes in
PLATE, TUBE, PARTS = "292eba9e-e5f8-4951-8038-e476a677b584", "b4216d5c-5c05-4788-a737-e6cd42c9f635", "824e331b-a798-479e-9276-5d35dc02df35"

PREFAB, COMPOSITE = "VRage:Keen.VRage.Core.Game.Definitions.PrefabDefinitionObjectBuilder", "VRage:Keen.VRage.DCS.Definitions.EntityCompositeDefinitionObjectBuilder"
BINDING, MODEL = "VRage:Keen.VRage.Multiplayer.Data.PrefabBindingDefinitionObjectBuilder", "VRage:Keen.VRage.Game.Components.Models.ModelComponentDefinitionObjectBuilder"
SIM = "Game2:Keen.Game2.Simulation."
MATERIAL = "VRage:Keen.VRage.Core.Render.Materials.Templates."
# How a material is drawn: these two are what the game's blocks and hand tools use. (The animated models' materials use
# the characters' - on a model without bones those come out as a purple blob.) And a stock material of either kind.
STILL, STILL_GLASS = "28b46a4e-18ee-459f-a3b1-f268e7a20801", "84886702-d56d-4404-a343-7fc98c238db8"
STOCK_MATERIAL, STOCK_GLASS = "55662330-1544-4f22-9a95-85007757f4eb", "8da30219-22f4-40bf-8ec9-05375316b5d6"
# The place to aim at to pick a dropped item up. The game takes the item's size from it too: without one, dropping the
# item crashes the game. (The stock items' are a metre each way as well.)
PICKUP = "ec312376-e391-4426-8df3-1a894d5a305c"
manifest = []
ours = lambda n: "b3e51f70-6a2c-4c1d-8e0f-5d94a7c5%04x" % n
key = lambda n: "b3e51f70-6a2c-4c1d-8e0f-5d94a7c6%04x" % n
ref = lambda g: "{G}" + g
delta = lambda keys, changed, removed: {"$DeltaEncoded": True, "Keys": keys, "Changed": changed, "Removed": removed}
update = lambda i, v: {"Kind": "Update", "Index": i, "Value": v}
more = lambda pairs: {"$DeltaEncoded": True, "RemovedKeys": [], "ModifiedKeys": [{"$Key": k, "$Value": v} for k, v in pairs]}
xyz = lambda x, y, z: {"X": x, "Y": y, "Z": z}


# Files of the other two lists in the folder (the models' and the blocks'): none of them may be written over.
TAKEN = {l.split("|")[1].strip() for n in ("manifest.txt", "blocks.txt") if os.path.exists(os.path.join(OUT, n))
         for l in open(os.path.join(OUT, n), encoding="utf-8") if "|" in l and not l.startswith("#")}


def write(guid, file, type_, value, origin):
    assert file not in TAKEN, file + " belongs to a model or a block: choose another name"
    with open(os.path.join(OUT, file), "w", encoding="utf-8", newline="\n") as f:
        json.dump({"$Bundles": V, "$Type": type_, "$Value": {"Guid": guid, **value}}, f, indent=2)
    manifest.append((guid, file, origin))


def item(base, stem, art, name, mass, seconds, needs, equip):
    """The item, its recipe, its picture and its model. Returns (item, model)."""
    it, recipe, model, picture = ours(base + 1), ours(base + 2), ours(base + 0x20), ours(base + 0x21)
    write(it, f"{stem}_ItemDefinition.def", SIM + "WorldObjects.Items.ItemDefinitionObjectBuilder", {
        "DisplayName": name, "Description": name + "Desc", "Icon": ref(picture), "MassPerUnit": mass, "Flags": "Stackable", "Type": "Item", "DefaultMetaData": None,
        "IsRareLoot": False, "ShouldAutoEquip": equip, "ShowDiscoveryFanfare": True, "ExplosiveRisk": 0}, "like " + ITEM)
    write(recipe, f"{stem}_ItemRecipeDefinition.def", SIM + "WorldObjects.CubeBlocks.Production.ItemConverters.ItemRecipeDefinitionObjectBuilder", {
        "DisplayNameOverride": None, "DescriptionOverride": None, "TimeToConvert": seconds * 10000000, "IconOverride": None,
        "Inputs": [{"Key": key(base + i), "Value": {"Item": g, "Amount": n}} for i, (g, n) in enumerate(needs)],
        "Outputs": [{"Key": key(base + 0x10), "Value": {"Item": it, "Amount": 1}}]}, "like " + RECIPE)
    manifest.append((model, f"{art}Item.vrm", "file")); manifest.append((picture, f"{art}Icon.png", "file"))
    return it, recipe, model


def materials(base, art, number, glow, glass):
    """The item model's own materials: the animated model's textures (Art/content.py: model number, then 02 to 04 and
    07 to 09), drawn as a still model is. Art/items.ps1 gives their GUIDs to the model."""
    tex = lambda k: ref("b3e51f70-6a2c-4c1d-8e0f-5d94a7c2%02d%02d" % (number, k))
    write(ours(base + 0x22), f"{art}Item_Material.def", MATERIAL + "PBRMaterialDefinitionObjectBuilder", {
        "DefaultState": STILL, "PinTextures": False, "CustomTexelDensity": None, "ColorMetalTexture": tex(2), "NormalRoughnessTexture": tex(3), "ExtensionsTexture": tex(4),
        "EmissivityMultiplier": glow}, "like " + STOCK_MATERIAL)
    if glass:
        write(ours(base + 0x23), f"{art}Item_GlassMaterial.def", MATERIAL + "PBRTransparentMaterialDefinitionObjectBuilder", {
            "DefaultState": STILL_GLASS, "PinTextures": False, "CustomTexelDensity": None, "ColorMetalTexture": tex(7), "NormalRoughnessTexture": tex(8), "ExtensionsTexture": tex(9),
            "EmissivityMultiplier": 0, "SpecularBaseColor": {"PackedValue": 4294967295}, "FresnelTightness": 0.001}, "like " + STOCK_GLASS)


def laid(base, stem, model, thrown):
    """What lies on the ground when the item is dropped. A thing that is thrown has to have the grenade's fuse, or the
    game refuses the throw; it gets that without the blast and the shrapnel. Returns the prefab."""
    binding, server, server_comp, client, client_comp, shape = (ours(base + i) for i in range(3, 9))
    pickup = {"Name": "pickup", "Transform": {"Transform": {"Position": xyz(0, 0, 0), "Orientation": {"X": 0, "Y": 0, "Z": 0, "W": 1}}, "EulerHint": xyz(0, 0, 0)},
              "Scale": xyz(1, 1, 1), "Type": PICKUP, "SupportingFracture": None, "HighlightSection": None}
    write(shape, f"{stem}Item_FloatingObjectModelComponent.def", MODEL, {"Model": ref(model), "Dummies": [{"Key": key(base + 0x20), "Value": pickup}], "SubpartColliderOffset": xyz(0, 0, 0)}, "like " + LAID_MODEL)
    if thrown:
        write(server_comp, f"{stem}Item_ServerComposition.def", COMPOSITE, {
            "TagSlots": {"$DeltaEncoded": True, "RemovedKeys": ["ThrowableExplosionComponent", "ThrowableShrapnelComponent"], "ModifiedKeys": []},
            "Components": delta(LAID_KEYS, [update(0, {"Definition": shape})], [BLAST, SHRAPNEL])}, LAID_SERVER_COMP)
        write(server, f"{stem}Item_Server.def", PREFAB, {"_entity": {"Definition": server_comp, "ObjectBuilders": delta(LAID_KEYS, [], [BLAST, SHRAPNEL])}}, LAID_SERVER)
        write(client_comp, f"{stem}Item_ClientComposition.def", COMPOSITE, {"Components": delta(LAID_CLIENT_KEYS, [update(0, {"Definition": shape})], [])}, LAID_CLIENT_COMP)
        write(client, f"{stem}Item_Client.def", PREFAB, {"_entity": {"Definition": client_comp, "ObjectBuilders": delta(LAID_CLIENT_KEYS, [], [])}}, LAID_CLIENT)
    else:
        write(server_comp, f"{stem}Item_ServerComposition.def", COMPOSITE, {"Components": delta(RIFLE_KEYS, [update(0, {"Definition": shape})], [])}, RIFLE_SERVER_COMP)
        write(server, f"{stem}Item_Server.def", PREFAB, {"_entity": {"Definition": server_comp}}, RIFLE_SERVER)
        write(client_comp, f"{stem}Item_ClientComposition.def", COMPOSITE, {"Components": delta(RIFLE_CLIENT_KEYS, [update(0, {"Definition": shape})], [])}, RIFLE_CLIENT_COMP)
        write(client, f"{stem}Item_Client.def", PREFAB, {"_entity": {"Definition": client_comp}}, RIFLE_CLIENT)
    write(binding, f"{stem}Item.def", BINDING, {"ServerComposite": server_comp, "ClientPrefab": client}, "like " + LAID_BINDING)
    return server


def tool(base, stem, name, model, picture, order, speed, lift, line, hold=None, offset=None):
    """The hand tool: the frag grenade's, with its own name, model and throw. Returns the prefab.
    hold: how the character holds it, by the name of the stock tool that is held so (the character's animations choose
    by it; without one: as a grenade, in one hand). offset: where the model is from the bone of the right hand that
    tools hang on, in metres (right, up, back)."""
    binding, server, server_comp, client, client_comp, what, hand, throw, arc, tile, place = (ours(base + i) for i in range(9, 0x14))
    write(what, f"{stem}_ToolComponentDefinition.def", SIM + "WorldObjects.Tools.ToolComponentDefinitionObjectBuilder", {"DisplayName": name, **({"Name": hold} if hold else {})}, TOOL_DEF)
    held = []
    if offset:
        write(place, f"{stem}_ToolBoneParentedPositionComponentDefinition.def", "Game2:Keen.Game2.Client.WorldObjects.Tools.BoneParentedPositionComponentDefinitionObjectBuilder",
              {"RiggedAnimatorTag": "FirstPersonAwareRiggingAnimator", "BoneName": "SE_RigR_Weapon_pin", "Offset": xyz(*offset)}, "like " + HAND_PLACE)
        held = [update(4, {"Definition": place})]
    write(hand, f"{stem}_HandToolModelComponentDefinition.def", MODEL, {"Model": ref(model), "Dummies": [], "SubpartColliderOffset": xyz(0, 0, 0)}, "like " + HAND_MODEL)
    write(throw, f"{stem}_ThrowableToolDefinition.def", SIM + "WorldObjects.Tools.ThrowableToolDefinitionObjectBuilder", {
        "ThrowSpeed": speed, "UpwardLift": lift, "ThrowCooldown": 12000000, "ReleaseDelay": 3500000, "ArmTime": 0, "ReleaseOffset": xyz(0.2, -0.25, -0.5),
        "NPCReleaseOffset": xyz(0.07, 0.33, -0.55), "FlightLayers": FLIGHT_LAYERS, "FlightGravity": FLIGHT_GRAVITY, "RandomReleaseOrientation": True,
        "MinFlipSpeed": 1.5, "MaxFlipSpeed": 3.5, "MinVerticalSpinSpeed": 1, "MaxVerticalSpinSpeed": 3, "MinRollSpeed": 1, "MaxRollSpeed": 3}, "like " + THROW)
    # Without a line: drawn no wider than nothing and only a blink long.
    write(arc, f"{stem}_ThrowableToolArcDefinition.def", "Game2:Keen.Game2.Client.WorldObjects.Tools.ThrowableToolArcDefinitionObjectBuilder", {
        "Throw": throw, "MaxTime": 30000000 if line else 500000, "LineMaterial": ARC_LINE, "LineWidth": 0.005 if line else 0.0, "LineTextureLength": 2.2, "HitDecal": ARC_DECAL}, "like " + ARC)
    write(server_comp, f"{stem}_ServerComposition.def", COMPOSITE, {
        "Components": delta(SERVER_KEYS, [update(2, {"Definition": what}), update(3, {"Definition": hand}), update(7, {"Definition": throw})], [])}, TOOL_SERVER_COMP)
    write(server, f"{stem}_Server.def", PREFAB, {"_entity": {"Definition": server_comp, "ObjectBuilders": delta(SERVER_KEYS, [], [])}}, TOOL_SERVER)
    write(client_comp, f"{stem}_ClientComposition.def", COMPOSITE, {
        "Components": delta(CLIENT_KEYS, [update(2, {"Definition": what}), update(3, {"Definition": hand})] + held + [update(14, {"Definition": arc})], [])}, TOOL_CLIENT_COMP)
    write(client, f"{stem}_Client.def", PREFAB, {"_entity": {"Definition": client_comp, "ObjectBuilders": delta(CLIENT_KEYS, [], [])}}, TOOL_CLIENT)
    write(binding, f"{stem}.def", BINDING, {"ServerComposite": server_comp, "ClientPrefab": client}, "like " + TOOL_BINDING)
    write(tile, f"{stem}_ToolTileDefinition.def", SIM + "StreamedUI.Categories.ToolTileDefinitionObjectBuilder", {
        "Name": name, "Order": order, "Subcategories": [{"Key": TILE_GROUP[0], "Value": TILE_GROUP[1]}], "Icon": ref(picture), "Description": name + "Desc", "ToolPrefab": server}, "like " + TILE)
    return server


# name keys: the texts are in Game/Items.cs
trap, trap_recipe, trap_model = item(0x100, "KemikTrap", "Trap", "AnimalsOfKemik_Trap", 1.5, 5, [(PLATE, 1), (PARTS, 2), (TUBE, 1)], True)
vessel, vessel_recipe, vessel_model = item(0x200, "KemikContainment", "Containment", "AnimalsOfKemik_Containment", 25, 15, [(PLATE, 6), (PARTS, 4), (TUBE, 4)], True)
saddle, saddle_recipe, saddle_model = item(0x300, "KemikSaddle", "Saddle", "AnimalsOfKemik_Saddle", 8, 8, [(PLATE, 2), (PARTS, 2), (TUBE, 2)], False)
materials(0x100, "Trap", 8, 8, True); materials(0x200, "Containment", 9, 5, True); materials(0x300, "Saddle", 7, 5, False)
trap_laid, vessel_laid, saddle_laid = laid(0x100, "KemikTrap", trap_model, True), laid(0x200, "KemikContainment", vessel_model, True), laid(0x300, "KemikSaddle", saddle_model, True)
trap_tool = tool(0x100, "KemikTrap", "AnimalsOfKemik_Trap", trap_model, ours(0x121), 10, 16, 0.13962634, True)
vessel_tool = tool(0x200, "KemikContainment", "AnimalsOfKemik_Containment", vessel_model, ours(0x221), 11, 4.5, 0.0, False)
# The saddle is held in both hands, as the game's hand drill is. It is not thrown: "throwing" it puts it on the Windmare
# before you (Game/Gear.cs takes the throw over), so it has the grenade's throw like the others, without a line.
saddle_tool = tool(0x300, "KemikSaddleTool", "AnimalsOfKemik_Saddle", saddle_model, ours(0x321), 12, 4.5, 0.0, False, hold="HandDrill", offset=(-0.18, 0.05, -0.2))

RECIPES = ours(1)
write(RECIPES, "Kemik_ItemRecipes.def", SIM + "WorldObjects.CubeBlocks.Production.ItemConverters.ItemRecipesDefinitionObjectBuilder",
      {"Recipes": [{"Key": key(i + 1), "Value": r} for i, r in enumerate((trap_recipe, vessel_recipe, saddle_recipe))]}, "like " + FORGE_TOOLS)
# The Gear Forge's Tools tab gets our list beside its own, and its output takes our items.
write(ours(0x10), "Kemik_Gearforge_ItemConverterDefinition.def", SIM + "WorldObjects.CubeBlocks.Production.ItemConverters.ItemConverterDefinitionObjectBuilder",
      {"RecipeDefinitions": more([(FORGE_TOOLS_TAB, [FORGE_TOOLS, RECIPES])])}, "override " + FORGE)
write(ours(0x11), "Kemik_Gearforge_InventoryOutDefinition.def", SIM + "WorldObjects.Items.InventoryDefinitionObjectBuilder",
      {"WhitelistedItems": {"$DeltaEncoded": True, "Removed": [], "Added": [trap, vessel, saddle]}}, "override " + FORGE_OUT)
# Which item a hand tool is, and what an item is when it lies on the ground.
write(ours(0x12), "Kemik_ToolsConfiguration.def", SIM + "WorldObjects.Characters.ToolsConfigurationObjectBuilder",
      {"ItemPrefabs": more([(trap_tool, trap), (vessel_tool, vessel), (saddle_tool, saddle)])}, "override " + TOOLS)
write(ours(0x13), "Kemik_FloatingObjectPrefabsConfiguration.def", SIM + "WorldObjects.FloatingObjects.FloatingObjectPrefabsConfigurationObjectBuilder",
      {"ItemPrefabs": more([(trap, trap_laid), (vessel, vessel_laid), (saddle, saddle_laid)])}, "override " + LAID_TABLE)

with open(os.path.join(OUT, "items.txt"), "w", encoding="utf-8", newline="\n") as f:
    f.write("# GUID | file | what it is: a copy of that stock definition, like it (its own), an override of it, or a file. Written by Art/itemdefs.py.\n")
    f.writelines(" | ".join(m) + "\n" for m in manifest)
print(len(manifest), "item entries")
