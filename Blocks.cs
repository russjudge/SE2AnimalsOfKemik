// Written by the scratch tool mkblocks.py from the game's own definitions (4.1.1.97): the server prefab of each stock
// block a station is built from, and the cells it fills about its own middle (0.25 m each; x right, y up, z back).
using System.Collections.Generic;

namespace SE2AnimalsOfKemik;

public static class Blocks
{
    /// <summary>Held: the sides on which the block can be joined to its neighbour (F forward, B backward, L, R, U, D -
    /// its own sides, before it is turned), from the mount points of its definition.</summary>
    public sealed record Kind(string Name, string Prefab, int[][] Boxes, string Held);

    public static readonly Dictionary<string, Kind> All = new()
    {
        ["ArmorCubeLight250"] = new("ArmorCubeLight250", "2eacbbf2-d8fb-4a78-91dc-7b492517ef97", [[-4, -4, -4, 5, 5, 5]], "FBLRUD"),
        ["ArmorSlab25Light"] = new("ArmorSlab25Light", "beba8aeb-ed76-4050-852f-ac8a86c36cec", [[-4, -4, 0, 5, 5, 0]], "FBLRUD"),
        ["InteriorWallFlat250"] = new("InteriorWallFlat250", "42dac1dc-b9e6-4991-ab0c-6d8655689198", [[-4, 1, 0, 5, 10, 0]], "FBLRUD"),
        ["InteriorWallFlatHalf250"] = new("InteriorWallFlatHalf250", "065e8520-f83e-4eb2-af67-81259d28acf1", [[-4, 1, 0, 5, 5, 0]], "FBLRUD"),
        ["WindowFlat250"] = new("WindowFlat250", "ab164863-ffb2-4abc-8ac9-0268b68f8c26", [[-4, -4, 0, 5, 5, 0]], "LRUD"),
        ["DeckPanel250"] = new("DeckPanel250", "03137fa1-9b64-4a22-8e6d-13e463d6ae57", [[-4, 0, -4, 5, 0, 5]], "FBLRUD"),
        ["CatwalkSquareBase250"] = new("CatwalkSquareBase250", "3d2c1117-cddd-4b66-a874-82ca2c91ea35", [[-4, 0, -4, 5, 0, 5]], "FBLRUD"),
        ["Locker200"] = new("Locker200", "4483cc82-a317-4d24-a1fc-843ad6c782bc", [[-1, -3, -1, 2, 4, 1]], "FBLRUD"),
        ["CargoContainer150"] = new("CargoContainer150", "a17bf3a3-8ffc-4543-925e-3c59ffb18c1b", [[-2, -2, -2, 3, 3, 3]], "FBLRUD"),
        ["Crate100"] = new("Crate100", "5af45f8e-7cea-466b-be56-539b6547ca5d", [[-1, 0, 0, 2, 1, 1]], "FBLRUD"),
        ["Barrel125"] = new("Barrel125", "3c1dc35e-a777-43c5-98ba-8aadf50ab339", [[0, -1, -1, 2, 3, 1]], "FBLRUD"),
        ["Battery250"] = new("Battery250", "b22450b6-ad1d-4902-a768-f54adb49516f", [[-4, -4, -4, 5, 5, 5]], "BLRUD"),
        ["LCDWide300"] = new("LCDWide300", "5c4e058b-ee32-4fb6-bcda-0dfdf97de0ba", [[-5, -2, 0, 6, 3, 0]], "BLRUD"),
        ["Button25"] = new("Button25", "4d5de4ed-fbe9-44ac-8852-1214cdf01861", [[1, 1, 0, 1, 1, 0]], "B"),
        ["Table250"] = new("Table250", "0a5464dd-6b26-44ef-a59f-e141c73869b0", [[-4, 2, -1, 5, 2, 1], [-4, -1, 1, 5, 1, 1]], "FBLRUD"),
        ["Laptop"] = new("Laptop", "5b119780-7c4d-43ad-93d2-befe7a8ee6c5", [[0, 0, 0, 1, 0, 1], [0, 1, 1, 1, 1, 1]], "D"),
        ["TubeRack"] = new("TubeRack", "36429635-61dc-44c8-9441-f3d41adc411e", [[0, 0, 0, 1, 0, 0]], "LRUD"),
        ["CoffeeMaker"] = new("CoffeeMaker", "612407a1-11bd-4a68-8f24-001c3a66adb4", [[0, 0, 0, 0, 1, 1]], "BLRUD"),
        ["Sink100"] = new("Sink100", "d5d8603b-ab74-4c2a-8efb-439384b33c84", [[-1, -1, -1, 2, 2, 1]], "FBLRUD"),
        ["InteriorLight50"] = new("InteriorLight50", "227454bb-268b-4326-b7f1-1dd127b72b83", [[0, 1, 0, 1, 1, 0]], "B"),
        ["Spotlight50"] = new("Spotlight50", "320d7ec4-1e5b-422f-a9a9-0b727de62b96", [[0, 0, 0, 1, 1, 1]], "BLRUD"),
        ["Truss250"] = new("Truss250", "51f0dfc6-5e58-4750-8857-f88474b0ac57", [[-4, -4, -4, 5, 5, -4], [-4, -4, -3, -4, 5, 5], [5, -4, -3, 5, 5, 5], [-3, -4, 5, 4, 5, 5]], "FBLRUD"),
        ["Antenna150"] = new("Antenna150", "a5936a12-7c60-4b15-8a78-09356c48c4cd", [[0, -2, 0, 0, 3, 0]], "D"),
        ["LightPanel150"] = new("LightPanel150", "00272e0a-8204-4251-a88c-c7b73c49f788", [[-2, -2, 0, 3, 3, 0]], "FBLRUD"),
        ["TrashBin"] = new("TrashBin", "6cc7ba3b-f1df-4231-b915-2fe14cdc2ba5", [[0, -1, 0, 1, 1, 1]], "BD"),
        ["FireExtinguisher"] = new("FireExtinguisher", "67e5f1a0-c4c6-447a-b7e4-5c3866cee12a", [[0, 0, 0, 0, 1, 0]], "B"),
        ["CircuitBreaker"] = new("CircuitBreaker", "a4ca385e-b6fa-4a2f-b999-c02b4b40548e", [[-1, 0, 0, 2, 1, 0]], "B"),
        ["HalfCoverWall125"] = new("HalfCoverWall125", "1777814e-d666-4a1b-8f2e-b4a44eb7db5c", [[-2, -1, 0, 2, 2, 0]], "D"),
        ["Bed200"] = new("Bed200", "35531cbf-3f6c-47ef-b882-7bddc9675f45", [[-3, 0, -1, 4, 3, 2]], "FBLRD"),
        ["SurvivalKit250"] = new("SurvivalKit250", "5423f352-f93d-4368-8941-f20a07b40358", [[-2, -4, -2, 3, 5, 3]], "FBLRUD"),
        ["SlidingDoorNarrow250"] = new("SlidingDoorNarrow250", "2e420bd1-8a02-4680-901d-14655204c043", [[-4, 1, 0, 5, 10, 1]], "FBLRUD"),
        ["ArmorCubeLight50"] = new("ArmorCubeLight50", "632d7385-12b9-47a6-802a-a610d0cbd1e0", [[0, 0, 0, 1, 1, 1]], "FBLRUD"),
        ["Timer50"] = new("Timer50", "598c333c-06f0-4df7-9874-27cf3c586ff5", [[0, 0, 0, 1, 1, 1]], "FBLRUD"),
        ["Stairs500"] = new("Stairs500", "91adfabe-2fd0-4f2e-9a95-2483740fccd3", [[-4, -4, -9, 5, -3, 10], [-4, -2, -7, 5, -2, 10], [-4, -1, -6, -4, -1, 10], [5, -1, -6, 5, -1, 10], [-3, -1, -5, 4, -1, 10], [-4, 0, -4, -4, 0, 10], [5, 0, -4, 5, 0, 10], [-3, 0, -3, 4, 0, 10], [-4, 1, -2, -4, 1, 10], [5, 1, -2, 5, 1, 10], [-3, 1, -1, 4, 1, 10], [-4, 2, 0, -4, 2, 10], [5, 2, 0, 5, 2, 10], [-3, 2, 1, 4, 2, 10], [-4, 3, 2, -4, 3, 10], [5, 3, 2, 5, 3, 10], [-3, 3, 3, 4, 3, 10], [-4, 4, 4, -4, 4, 10], [5, 4, 4, 5, 4, 10], [-3, 4, 5, 4, 4, 10], [-4, 5, 6, -4, 5, 10], [5, 5, 6, 5, 5, 10], [-3, 5, 7, 4, 5, 10]], "FBLRUD"),
        ["InteriorWallPillarFlat250"] = new("InteriorWallPillarFlat250", "cfaae598-113e-45ce-9a10-c7fce6596e47", [[0, 1, 0, 0, 10, 0]], "FBLRUD"),
        ["Sensor25"] = new("Sensor25", "17918113-bdb8-4bb3-8fc8-d6327f9a7988", [[0, 0, 0, 0, 0, 0]], "B"),
        ["SoundBlock25"] = new("SoundBlock25", "dce3d51e-32e3-44b1-83d4-404a7811e17b", [[0, 0, 0, 0, 0, 0]], "B"),
        ["CargoContainer250"] = new("CargoContainer250", "51e6d0e7-6f67-4d22-8204-7b45453dbd1b", [[-4, -4, -4, 5, 5, 5]], "FBLRUD"),
        ["LightPanel250"] = new("LightPanel250", "0a66017b-7412-42e3-8d27-6e73d53afe0b", [[-4, -4, 0, 5, 5, 0]], "FBLRUD"),
        ["OxygenTank150"] = new("OxygenTank150", "a02e2323-bd7d-42c7-91ea-acaebb7ba316", [[-2, -2, -2, 3, 3, 3]], "FBLRUD"),
        ["Handrail250"] = new("Handrail250", "835f4fe1-908d-4acd-bf41-88c0103d832d", [[1, -1, -4, 1, 2, 5]], "D"),
        ["Kitchen250"] = new("Kitchen250", "35109b62-7d84-4578-b3f8-4ad72e0e1b95", [[-4, -4, -1, 5, -1, 1], [-4, 0, -1, -2, 5, 1], [-1, 3, -1, 5, 5, 1], [-1, 2, 0, 1, 2, 1], [5, 0, 1, 5, 2, 1]], "FBLRUD"),
        ["Toilet100"] = new("Toilet100", "b96cb3e7-5f58-4e00-9051-0aef1c0999a6", [[-1, -1, -1, 2, 1, 2]], "BLRD"),
        ["Shower250"] = new("Shower250", "d52282ff-5d1f-400a-ae1d-de036ef1de69", [[-2, -4, -2, 2, 5, 2]], "FBLRUD"),
        ["Seat150"] = new("Seat150", "1df65476-693e-4cfe-87cf-563cab9bad2b", [[-1, -2, -1, 2, -1, 2], [-1, 0, -1, -1, 0, 2], [2, 0, -1, 2, 0, 2], [0, 0, 1, 1, 3, 2], [-1, 1, 1, -1, 3, 2], [2, 1, 1, 2, 3, 2]], "D"),
        ["LCDWide500"] = new("LCDWide500", "57fca627-b35e-4e42-a3de-ec803a0df0f2", [[-9, -4, 0, 10, 5, 0]], "BLRUD"),
        ["LCDFlat250"] = new("LCDFlat250", "5695efd8-95ee-41da-b3c1-8f52cc94c1e2", [[-4, -4, 0, 5, 5, 0]], "BLRUD"),
        ["Reactor250"] = new("Reactor250", "9044593f-24f8-48d2-b6f8-8285c6e2766b", [[-4, 1, -4, 5, 10, 5]], "FBLRUD"),
        ["Warhead250"] = new("Warhead250", "f43853a0-6fed-4669-b523-38627d6da153", [[-3, -4, -4, 4, 5, 5], [-4, -2, -4, -4, 3, 5], [5, -2, -4, 5, 3, 5], [-4, -4, -3, -4, -3, 4], [5, -4, -3, 5, -3, 4], [-4, 4, -3, -4, 5, 4], [5, 4, -3, 5, 5, 4]], "FBLRUD"),
        ["WallInsertVent"] = new("WallInsertVent", "b8655d4b-1fbd-4ce5-a5fb-bb50cff5bd17", [[-1, -2, -2, 2, 3, 0], [-2, -1, -2, -2, 2, 0], [3, -1, -2, 3, 2, 0], [-2, -2, -1, -2, -2, 0], [3, -2, -1, 3, -2, 0], [-2, 3, -1, -2, 3, 0], [3, 3, -1, 3, 3, 0]], "BLRUD"),
        ["Spotlight250"] = new("Spotlight250", "b0f3d403-87d4-4202-9c2a-a47539f7fd02", [[-1, -4, -4, 2, 5, 5], [-3, -3, -4, -2, 4, 5], [3, -3, -4, 4, 4, 5], [-4, -1, -4, -4, 2, 5], [5, -1, -4, 5, 2, 5]], "BLRUD"),
        ["CatwalkSquareBase250"] = new("CatwalkSquareBase250", "3d2c1117-cddd-4b66-a874-82ca2c91ea35", [[-4, 0, -4, 5, 0, 5]], "FBLRUD"),
        // (The plugin's own block: the Side Contracts terminal, Art\blockdefs.py.)
        ["KemikDesk"] = new("KemikDesk", "b3e51f70-6a2c-4c1d-8e0f-5d94a7c30503", [[-1, -3, 0, 2, 3, 1]], "D"),
    };
}
