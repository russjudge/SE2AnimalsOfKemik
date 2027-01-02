// Written by the scratch tool mkblocks.py from the game's own definitions (4.1.1.97): the server prefab of each stock
// block a station is built from, and the cells it fills about its own middle (0.25 m each; x right, y up, z back).
using System.Collections.Generic;

namespace SE2AnimalsOfKemik;

public static class Blocks
{
    public sealed record Kind(string Name, string Prefab, int[][] Boxes);

    public static readonly Dictionary<string, Kind> All = new()
    {
        ["ArmorCubeLight250"] = new("ArmorCubeLight250", "2eacbbf2-d8fb-4a78-91dc-7b492517ef97", [[-4, -4, -4, 5, 5, 5]]),
        ["ArmorSlab25Light"] = new("ArmorSlab25Light", "beba8aeb-ed76-4050-852f-ac8a86c36cec", [[-4, -4, 0, 5, 5, 0]]),
        ["InteriorWallFlat250"] = new("InteriorWallFlat250", "42dac1dc-b9e6-4991-ab0c-6d8655689198", [[-4, 1, 0, 5, 10, 0]]),
        ["InteriorWallFlatHalf250"] = new("InteriorWallFlatHalf250", "065e8520-f83e-4eb2-af67-81259d28acf1", [[-4, 1, 0, 5, 5, 0]]),
        ["WindowFlat250"] = new("WindowFlat250", "ab164863-ffb2-4abc-8ac9-0268b68f8c26", [[-4, -4, 0, 5, 5, 0]]),
        ["DeckPanel250"] = new("DeckPanel250", "03137fa1-9b64-4a22-8e6d-13e463d6ae57", [[-4, 0, -4, 5, 0, 5]]),
        ["CatwalkSquareBase250"] = new("CatwalkSquareBase250", "3d2c1117-cddd-4b66-a874-82ca2c91ea35", [[-4, 0, -4, 5, 0, 5]]),
        ["Locker200"] = new("Locker200", "4483cc82-a317-4d24-a1fc-843ad6c782bc", [[-1, -3, -1, 2, 4, 1]]),
        ["CargoContainer150"] = new("CargoContainer150", "a17bf3a3-8ffc-4543-925e-3c59ffb18c1b", [[-2, -2, -2, 3, 3, 3]]),
        ["Crate100"] = new("Crate100", "5af45f8e-7cea-466b-be56-539b6547ca5d", [[-1, 0, 0, 2, 1, 1]]),
        ["Barrel125"] = new("Barrel125", "3c1dc35e-a777-43c5-98ba-8aadf50ab339", [[0, -1, -1, 2, 3, 1]]),
        ["Battery250"] = new("Battery250", "b22450b6-ad1d-4902-a768-f54adb49516f", [[-4, -4, -4, 5, 5, 5]]),
        ["LCDWide300"] = new("LCDWide300", "5c4e058b-ee32-4fb6-bcda-0dfdf97de0ba", [[-5, -2, 0, 6, 3, 0]]),
        ["Button25"] = new("Button25", "4d5de4ed-fbe9-44ac-8852-1214cdf01861", [[1, 1, 0, 1, 1, 0]]),
        ["Table250"] = new("Table250", "0a5464dd-6b26-44ef-a59f-e141c73869b0", [[-4, 2, -1, 5, 2, 1], [-4, -1, 1, 5, 1, 1]]),
        ["Laptop"] = new("Laptop", "5b119780-7c4d-43ad-93d2-befe7a8ee6c5", [[0, 0, 0, 1, 0, 1], [0, 1, 1, 1, 1, 1]]),
        ["TubeRack"] = new("TubeRack", "36429635-61dc-44c8-9441-f3d41adc411e", [[0, 0, 0, 1, 0, 0]]),
        ["CoffeeMaker"] = new("CoffeeMaker", "612407a1-11bd-4a68-8f24-001c3a66adb4", [[0, 0, 0, 0, 1, 1]]),
        ["Sink100"] = new("Sink100", "d5d8603b-ab74-4c2a-8efb-439384b33c84", [[-1, -1, -1, 2, 2, 1]]),
        ["InteriorLight50"] = new("InteriorLight50", "227454bb-268b-4326-b7f1-1dd127b72b83", [[0, 1, 0, 1, 1, 0]]),
        ["Spotlight50"] = new("Spotlight50", "320d7ec4-1e5b-422f-a9a9-0b727de62b96", [[0, 0, 0, 1, 1, 1]]),
        ["Truss250"] = new("Truss250", "51f0dfc6-5e58-4750-8857-f88474b0ac57", [[-4, -4, -4, 5, 5, -4], [-4, -4, -3, -4, 5, 5], [5, -4, -3, 5, 5, 5], [-3, -4, 5, 4, 5, 5]]),
        ["Antenna150"] = new("Antenna150", "a5936a12-7c60-4b15-8a78-09356c48c4cd", [[0, -2, 0, 0, 3, 0]]),
        ["LightPanel150"] = new("LightPanel150", "00272e0a-8204-4251-a88c-c7b73c49f788", [[-2, -2, 0, 3, 3, 0]]),
        ["TrashBin"] = new("TrashBin", "6cc7ba3b-f1df-4231-b915-2fe14cdc2ba5", [[0, -1, 0, 1, 1, 1]]),
        ["FireExtinguisher"] = new("FireExtinguisher", "67e5f1a0-c4c6-447a-b7e4-5c3866cee12a", [[0, 0, 0, 0, 1, 0]]),
        ["CircuitBreaker"] = new("CircuitBreaker", "a4ca385e-b6fa-4a2f-b999-c02b4b40548e", [[-1, 0, 0, 2, 1, 0]]),
        ["HalfCoverWall125"] = new("HalfCoverWall125", "1777814e-d666-4a1b-8f2e-b4a44eb7db5c", [[-2, -1, 0, 2, 2, 0]]),
        ["Bed200"] = new("Bed200", "35531cbf-3f6c-47ef-b882-7bddc9675f45", [[-3, 0, -1, 4, 3, 2]]),
        ["SurvivalKit250"] = new("SurvivalKit250", "5423f352-f93d-4368-8941-f20a07b40358", [[-2, -4, -2, 3, 5, 3]]),
        ["SlidingDoorNarrow250"] = new("SlidingDoorNarrow250", "2e420bd1-8a02-4680-901d-14655204c043", [[-4, 1, 0, 5, 10, 1]]),
        ["ArmorCubeLight50"] = new("ArmorCubeLight50", "632d7385-12b9-47a6-802a-a610d0cbd1e0", [[0, 0, 0, 1, 1, 1]]),
        ["Timer50"] = new("Timer50", "598c333c-06f0-4df7-9874-27cf3c586ff5", [[0, 0, 0, 1, 1, 1]]),
        // (The plugin's own block: the Side Contracts terminal, Art\blockdefs.py.)
        ["KemikDesk"] = new("KemikDesk", "b3e51f70-6a2c-4c1d-8e0f-5d94a7c30503", [[-1, -3, 0, 2, 3, 1]]),
    };
}
