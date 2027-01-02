using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Level on the scene: a mesh for every room and corridor, and separate doors.
    /// It is built from a level and never changes it.
    /// </summary>
    public sealed class RoguelikeLevelRoot : MonoBehaviour
    {
        private const string ROOT_NAME = "Level";
        private const float DOOR_THICKNESS = 0.2f;
        private const float SECRET_WALL_SECONDS = 0.6f;

        // It is in Resources, so its shader gets into a build.
        private const string BASE_MATERIAL_PATH = "Styles/Roguelike/Level";

        private static readonly int TEXELS_PER_UNIT_ID = Shader.PropertyToID("_TexelsPerUnit");

        // Runtime meshes and materials are not freed together with their objects.
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly Dictionary<Texture2D, Material> _materials = new Dictionary<Texture2D, Material>();
        private readonly Dictionary<Vector2Int, RoguelikeDoor> _doors = new Dictionary<Vector2Int, RoguelikeDoor>();
        private readonly Dictionary<int, GameObject> _rooms = new Dictionary<int, GameObject>();
        private RoguelikeLevelStyle _style;
        private Material _baseMaterial;
        private bool _isLastLevel;

        public static RoguelikeLevelRoot Create(RoguelikeLevel level, RoguelikeLevelStyle style, bool isLastLevel)
        {
            RoguelikeLevelRoot root = new GameObject(ROOT_NAME).AddComponent<RoguelikeLevelRoot>();
            root.Build(level, style, isLastLevel);
            return root;
        }

        /// <summary>Does nothing for a cell without a door.</summary>
        public void SetDoorOpen(Vector2Int cell, bool isOpen)
        {
            if (_doors.TryGetValue(cell, out RoguelikeDoor door))
                door.SetOpen(isOpen);
        }

        /// <summary>The wall goes up into the ceiling. The host room and the room behind the wall get a new mesh.</summary>
        /// <param name="level">Already has floor in place of the wall.</param>
        public void OpenSecretWall(RoguelikeLevel level, Vector2Int cell)
        {
            RoguelikeLevelMeshBuilder builder = new RoguelikeLevelMeshBuilder(level, _style, _isLastLevel);
            for (int i = 0; i < level.Rooms.Count; i++)
            {
                // The wall cell belongs to the host. The secret room draws its own face of that wall.
                if (!TouchesCell(level.Rooms[i].Bounds, cell))
                    continue;

                if (_rooms.TryGetValue(i, out GameObject room))
                    Destroy(room);

                AddRoom(level, i, builder);
            }

            GameObject wall = AddPart($"Secret wall {cell.x},{cell.y}", builder.BuildSecretWall(cell));
            if (wall != null)
                wall.AddComponent<RoguelikeDoor>().OpenSlowly(SECRET_WALL_SECONDS);
        }

        private void AddRoom(RoguelikeLevel level, int index, RoguelikeLevelMeshBuilder builder)
        {
            RoguelikeLevelRoom room = level.Rooms[index];
            _rooms[index] = AddPart($"Room {index} {room.RoomId}", builder.Build(GetCells(room.Bounds)));
        }

        private void Build(RoguelikeLevel level, RoguelikeLevelStyle style, bool isLastLevel)
        {
            _style = style;
            _isLastLevel = isLastLevel;
            _baseMaterial = Resources.Load<Material>(BASE_MATERIAL_PATH);
            RoguelikeLevelMeshBuilder builder = new RoguelikeLevelMeshBuilder(level, style, isLastLevel);
            for (int i = 0; i < level.Rooms.Count; i++)
                AddRoom(level, i, builder);

            foreach (RoguelikeLevelConnection connection in level.Connections)
            {
                if (connection.Corridor.Count > 0)
                    AddPart($"Corridor {connection.FirstRoom}-{connection.SecondRoom}", builder.Build(connection.Corridor));
            }

            AddDoors(RoguelikeDoorFinder.Find(level));
            AddObjects(level);
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes)
                Destroy(mesh);

            foreach (Material material in _materials.Values)
                Destroy(material);
        }

        private void AddDoors(List<RoguelikeDoorPlace> doors)
        {
            GameObject prefab = _style.GetObject(RoguelikeRoomSymbols.REQUIRED_PASSAGE);
            if (doors.Count == 0 || (prefab == null && _style.DoorTexture == null))
                return;

            List<Texture2D> textures = new List<Texture2D>();
            Mesh mesh = prefab == null ? CreateDoorMesh(textures) : null;
            foreach (RoguelikeDoorPlace door in doors)
            {
                Transform part = prefab == null
                    ? AddRenderer($"Door {door.Cell.x},{door.Cell.y}", mesh, textures)
                    : Instantiate(prefab, transform).transform;
                part.SetPositionAndRotation(
                    RoguelikeLevelGeometry.GetFloorCenter(door.Cell),
                    Quaternion.LookRotation(RoguelikeLevelGeometry.GetDirection(door.Way)));
                _doors.Add(door.Cell, part.gameObject.AddComponent<RoguelikeDoor>());
            }
        }

        private void AddObjects(RoguelikeLevel level)
        {
            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    // Objects of passages are doors, they are placed separately.
                    Vector2Int cell = new Vector2Int(x, y);
                    char symbol = level.GetSymbol(cell);
                    GameObject prefab = RoguelikeRoomSymbols.IsFloor(symbol) ? _style.GetObject(symbol) : null;
                    if (prefab != null)
                        Instantiate(prefab, RoguelikeLevelGeometry.GetFloorCenter(cell), Quaternion.identity, transform);
                }
            }
        }

        private Mesh CreateDoorMesh(List<Texture2D> textures)
        {
            RoguelikeMeshData data = new RoguelikeMeshData();
            Vector3 up = Vector3.up * RoguelikeLevelGeometry.WALL_HEIGHT;
            Vector3 right = Vector3.right * RoguelikeLevelGeometry.CELL_SIZE;
            Vector3 toFront = Vector3.back * (DOOR_THICKNESS * 0.5f);
            Color color = new Color(1f, 1f, 1f, 0f);
            data.AddQuad(_style.DoorTexture, up * 0.5f + toFront, right, up, 0, color, color);
            data.AddQuad(_style.DoorTexture, up * 0.5f - toFront, -right, up, 0, color, color);
            return data.ToMesh("Door", textures);
        }

        // Every texture has one material for the whole level.
        private Material GetMaterial(Texture2D texture)
        {
            if (_materials.TryGetValue(texture, out Material material))
                return material;

            material = new Material(_baseMaterial) { name = texture.name, mainTexture = texture };
            material.SetFloat(TEXELS_PER_UNIT_ID, texture.height / RoguelikeLevelGeometry.CELL_SIZE);
            _materials.Add(texture, material);
            return material;
        }

        // Null when there is nothing to show.
        private GameObject AddPart(string partName, RoguelikeMeshData data)
        {
            if (data.IsEmpty)
                return null;

            List<Texture2D> textures = new List<Texture2D>();
            return AddRenderer(partName, data.ToMesh(partName, textures), textures).gameObject;
        }

        private Transform AddRenderer(string partName, Mesh mesh, List<Texture2D> textures)
        {
            if (!_meshes.Contains(mesh))
                _meshes.Add(mesh);

            Material[] materials = new Material[textures.Count];
            for (int i = 0; i < materials.Length; i++)
                materials[i] = GetMaterial(textures[i]);

            GameObject part = new GameObject(partName);
            part.transform.SetParent(transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer meshRenderer = part.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterials = materials;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part.transform;
        }

        private static IEnumerable<Vector2Int> GetCells(RectInt bounds)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                    yield return new Vector2Int(x, y);
            }
        }

        private static bool TouchesCell(RectInt bounds, Vector2Int cell)
        {
            if (bounds.Contains(cell))
                return true;

            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                if (bounds.Contains(cell + direction))
                    return true;
            }

            return false;
        }
    }
}
