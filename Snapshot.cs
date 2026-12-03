using System;
using System.Collections.Generic;
using System.Diagnostics;
using ZenExternal.M;
using ZenExternal.Native;

namespace ZenExternal.Game
{
    /// <summary>One part of a character we track for skeleton / aiming.</summary>
    public sealed class Bone
    {
        public string Name;
        public ulong Part;
        public ulong Primitive;
        public Vector3 Position;
    }

    public sealed class Entity
    {
        public ulong Model;
        public ulong Humanoid;
        public ulong HeadPart;
        public ulong RootPart;
        public ulong HeadPrimitive;
        public ulong RootPrimitive;

        public string Name;
        public string DisplayName;
        public bool IsLocal;
        public bool IsPlayer;

        public float Health;
        public float MaxHealth;
        public float HeadSizeY;

        public Vector3 HeadPosition;
        public Vector3 RootPosition;
        public float Distance;

        public List<Bone> Bones = new List<Bone>();

        public bool Alive { get { return Health > 0f; } }
    }

    /// <summary>
    /// Everything needed to draw/aim for one frame. The entity structure is
    /// rebuilt on a slow timer (models come and go), positions every frame.
    /// </summary>
    public sealed class Snapshot
    {
        private static readonly string[] BoneNames =
        {
            "Head", "UpperTorso", "LowerTorso", "Torso",
            "LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm",
            "LeftHand", "RightHand", "LeftUpperLeg", "RightUpperLeg",
            "LeftLowerLeg", "RightLowerLeg", "LeftFoot", "RightFoot"
        };

        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly Rbx _rbx;

        private long _lastRoot = -10000;
        private long _lastEntities = -10000;

        public ulong VisualEngine;
        public ulong DataModel;
        public ulong Workspace;
        public ulong Camera;
        public ulong PlayersService;
        public ulong LocalPlayer;

        public string LocalPlayerName = "";
        public Vector3 CameraPosition;
        public Vector2 Dimensions = new Vector2(1920, 1080);
        public float[] ViewMatrix = new float[16];

        public Entity[] Entities = new Entity[0];
        public string GameName = "";

        public Snapshot(Memory mem)
        {
            _rbx = new Rbx(mem);
        }

        public void Refresh(Memory mem)
        {
            var now = _clock.ElapsedMilliseconds;

            if (DataModel == 0 || now - _lastRoot > 3000)
            {
                ResolveRoots(mem);
                _lastRoot = now;
            }

            if (DataModel == 0)
                return;

            if (now - _lastEntities > 400)
            {
                RebuildEntities(mem);
                _lastEntities = now;
            }

            UpdateView(mem);
            UpdatePositions(mem);
        }

        private void ResolveRoots(Memory mem)
        {
            VisualEngine = mem.ReadU64(mem.ModuleBase + Offsets.VisualEngine);
            if (VisualEngine < 0x10000)
                VisualEngine = 0;

            ulong fakeDataModel;
            if (VisualEngine != 0)
                fakeDataModel = mem.ReadU64(VisualEngine + Offsets.VisualEngineFields.FakeDataModel);
            else
                fakeDataModel = mem.ReadU64(mem.ModuleBase + Offsets.FakeDataModel);

            if (fakeDataModel < 0x10000)
                return;

            DataModel = mem.ReadU64(fakeDataModel + Offsets.FakeDataModelFields.RealDataModel);
            if (DataModel < 0x10000)
            {
                DataModel = 0;
                return;
            }

            Workspace = mem.ReadU64(DataModel + Offsets.DataModel.Workspace);
            Camera = Workspace > 0x10000 ? mem.ReadU64(Workspace + Offsets.Workspace.CurrentCamera) : 0;
            PlayersService = _rbx.FindChildOfClass(DataModel, "Players");
            LocalPlayer = PlayersService > 0x10000 ? mem.ReadU64(PlayersService + Offsets.Player.LocalPlayer) : 0;
            LocalPlayerName = LocalPlayer > 0x10000 ? (_rbx.Name(LocalPlayer) ?? "") : "";
            GameName = _rbx.Name(DataModel) ?? "";
        }

        private void UpdateView(Memory mem)
        {
            if (VisualEngine != 0)
            {
                var matrix = mem.ReadFloats(VisualEngine + Offsets.VisualEngineFields.ViewMatrix, 16);
                if (matrix != null)
                    ViewMatrix = matrix;

                var dims = mem.ReadVector2(VisualEngine + Offsets.VisualEngineFields.Dimensions);
                if (dims.X > 32 && dims.Y > 32)
                    Dimensions = dims;
            }

            if (Camera < 0x10000)
                return;

            CameraPosition = mem.ReadVector3(Camera + Offsets.Camera.Position);

            if (VisualEngine == 0)
            {
                Dimensions = mem.ReadVector2(Camera + Offsets.Camera.ViewportSize);
                if (Dimensions.X < 32 || Dimensions.Y < 32)
                    Dimensions = new Vector2(1920, 1080);
                ViewMatrix = BuildViewMatrix(mem);
            }
        }

        /// <summary>
        /// Fallback: rebuild the same column major view matrix from the camera
        /// CFrame when the VisualEngine matrix cannot be read.
        /// </summary>
        private float[] BuildViewMatrix(Memory mem)
        {
            var rot = mem.ReadFloats(Camera + Offsets.Camera.Rotation, 9);
            if (rot == null)
                return new float[16];

            // camera basis columns from the row major 3x3
            var right = new Vector3(rot[0], rot[3], rot[6]);
            var up = new Vector3(rot[1], rot[4], rot[7]);
            var forward = new Vector3(-rot[2], -rot[5], -rot[8]);
            var eye = CameraPosition;

            var fov = mem.ReadF32(Camera + Offsets.Camera.FieldOfView);
            if (fov <= 0.01f)
                fov = 1.22f;

            var tan = F.Tan(fov * 0.5f);
            var aspect = Dimensions.Y > 1 ? Dimensions.X / Dimensions.Y : 1.777f;
            var scaleX = 1f / (tan * aspect);
            var scaleY = 1f / tan;

            var m = new float[16];
            m[0] = right.X * scaleX;
            m[1] = right.Y * scaleX;
            m[2] = right.Z * scaleX;
            m[3] = -Vector3.Dot(right, eye) * scaleX;

            m[4] = up.X * scaleY;
            m[5] = up.Y * scaleY;
            m[6] = up.Z * scaleY;
            m[7] = -Vector3.Dot(up, eye) * scaleY;

            m[12] = forward.X;
            m[13] = forward.Y;
            m[14] = forward.Z;
            m[15] = -Vector3.Dot(forward, eye);
            return m;
        }

        private void RebuildEntities(Memory mem)
        {
            if (Workspace < 0x10000)
            {
                Entities = new Entity[0];
                return;
            }

            // player name -> display name, so ESP can show "Shegoingzen" instead of the username
            var playerNames = new Dictionary<string, string>(StringComparer.Ordinal);
            if (PlayersService > 0x10000)
            {
                foreach (var player in _rbx.Children(PlayersService))
                {
                    if (_rbx.ClassName(player) != "Player")
                        continue;

                    var name = _rbx.Name(player);
                    if (string.IsNullOrEmpty(name))
                        continue;

                    var display = mem.ReadStdString(player + Offsets.Player.DisplayName);
                    if (string.IsNullOrEmpty(display))
                        display = name;

                    // games sometimes name the character after the display name instead
                    playerNames[name] = display;
                    playerNames[display] = display;
                }
            }

            var all = new List<Entity>(128);
            foreach (var child in _rbx.Children(Workspace))
            {
                if (child < 0x10000)
                    continue;

                CollectModels(mem, child, all, 0);
            }

            // prefer real player characters; fall back to every humanoid rig
            var players = new List<Entity>(64);
            foreach (var entity in all)
            {
                string display;
                if (entity.Name != null && playerNames.TryGetValue(entity.Name, out display))
                {
                    entity.DisplayName = display;
                    entity.IsPlayer = true;
                    players.Add(entity);
                }
            }

            var chosen = players.Count > 0 ? players : all;
            foreach (var entity in chosen)
            {
                if (entity.DisplayName == null)
                    entity.DisplayName = entity.Name ?? "";
                entity.IsLocal = LocalPlayerName.Length > 0 && entity.Name == LocalPlayerName;
                entity.Distance = Vector3.Distance(entity.HeadPosition, CameraPosition);
            }

            Entities = chosen.ToArray();
        }

        private void CollectModels(Memory mem, ulong instance, List<Entity> output, int depth)
        {
            if (depth > 3 || instance < 0x10000)
                return;

            var className = _rbx.ClassName(instance);

            if (className == "Model")
            {
                var humanoid = _rbx.FindChildOfClass(instance, "Humanoid");
                if (humanoid > 0x10000)
                {
                    var entity = BuildEntity(mem, instance, humanoid);
                    if (entity != null)
                        output.Add(entity);
                }

                return;
            }

            if (className == "Folder" || className == "Workspace" || className == "Configuration")
            {
                foreach (var child in _rbx.Children(instance))
                    CollectModels(mem, child, output, depth + 1);
            }
        }

        private Entity BuildEntity(Memory mem, ulong model, ulong humanoid)
        {
            ulong head = 0, root = 0;

            foreach (var child in _rbx.Children(model))
            {
                var name = _rbx.Name(child);
                if (name == "Head")
                    head = child;
                else if (name == "HumanoidRootPart")
                    root = child;
            }

            if (head == 0)
            {
                var primary = mem.ReadU64(model + Offsets.Model.PrimaryPart);
                if (primary > 0x10000)
                    head = primary;
            }

            if (head == 0)
                return null;

            var headPrim = mem.ReadU64(head + Offsets.BasePart.Primitive);
            if (headPrim < 0x10000)
                return null;

            if (root == 0)
                root = mem.ReadU64(humanoid + Offsets.Humanoid.HumanoidRootPart);

            var rootPrim = root > 0x10000 ? mem.ReadU64(root + Offsets.BasePart.Primitive) : 0;

            var entity = new Entity
            {
                Model = model,
                Humanoid = humanoid,
                HeadPart = head,
                RootPart = root,
                HeadPrimitive = headPrim,
                RootPrimitive = rootPrim,
                Name = _rbx.Name(model) ?? "",
                HeadSizeY = mem.ReadVector3(headPrim + Offsets.Primitive.Size).Y,
            };

            if (entity.HeadSizeY <= 0f || entity.HeadSizeY > 20f)
                entity.HeadSizeY = 1.2f;

            var humanoidName = mem.ReadStdString(humanoid + Offsets.Humanoid.DisplayName);
            if (!string.IsNullOrEmpty(humanoidName))
                entity.DisplayName = humanoidName;

            entity.HeadPosition = mem.ReadVector3(headPrim + Offsets.Primitive.Position);
            entity.RootPosition = rootPrim > 0x10000
                ? mem.ReadVector3(rootPrim + Offsets.Primitive.Position)
                : entity.HeadPosition - new Vector3(0, 2.5f, 0);

            // skeleton parts (only the ones the rig actually has)
            foreach (var child in _rbx.Children(model))
            {
                var name = _rbx.Name(child);
                if (name == null)
                    continue;

                var wanted = false;
                foreach (var boneName in BoneNames)
                {
                    if (boneName == name)
                    {
                        wanted = true;
                        break;
                    }
                }

                if (!wanted)
                    continue;

                var prim = mem.ReadU64(child + Offsets.BasePart.Primitive);
                if (prim < 0x10000)
                    continue;

                entity.Bones.Add(new Bone
                {
                    Name = name,
                    Part = child,
                    Primitive = prim,
                    Position = mem.ReadVector3(prim + Offsets.Primitive.Position),
                });
            }

            return entity;
        }

        private void UpdatePositions(Memory mem)
        {
            foreach (var entity in Entities)
            {
                if (entity.HeadPrimitive > 0x10000)
                    entity.HeadPosition = mem.ReadVector3(entity.HeadPrimitive + Offsets.Primitive.Position);

                if (entity.RootPrimitive > 0x10000)
                    entity.RootPosition = mem.ReadVector3(entity.RootPrimitive + Offsets.Primitive.Position);

                if (entity.Humanoid > 0x10000)
                {
                    entity.Health = mem.ReadF32(entity.Humanoid + Offsets.Humanoid.Health);
                    entity.MaxHealth = mem.ReadF32(entity.Humanoid + Offsets.Humanoid.MaxHealth);
                    if (entity.MaxHealth <= 0f)
                        entity.MaxHealth = 100f;
                }

                for (var i = 0; i < entity.Bones.Count; i++)
                {
                    var bone = entity.Bones[i];
                    bone.Position = mem.ReadVector3(bone.Primitive + Offsets.Primitive.Position);
                }

                entity.Distance = Vector3.Distance(entity.HeadPosition, CameraPosition);
            }
        }

        /// <summary>Closest non-local entity whose aim point is inside the pixel FOV box.</summary>
        public Entity BestTarget(float fovPixels, bool head)
        {
            var center = new Vector2(Dimensions.X * 0.5f, Dimensions.Y * 0.5f);
            Entity best = null;
            var bestDelta = float.MaxValue;

            foreach (var entity in Entities)
            {
                if (entity.IsLocal || entity.Health <= 0f)
                    continue;

                if (entity.Distance > Settings.MaxDistance)
                    continue;

                var aimPoint = head ? entity.HeadPosition : entity.HeadPosition - new Vector3(0, 1.2f, 0);

                Vector2 screen;
                if (!W2S.WorldToScreen(ViewMatrix, aimPoint, Dimensions, out screen))
                    continue;

                var delta = Vector2.Distance(screen, center);
                if (delta > fovPixels || delta >= bestDelta)
                    continue;

                bestDelta = delta;
                best = entity;
            }

            return best;
        }

        public Vector3 AimPoint(Entity entity)
        {
            return Settings.AimTargetHead
                ? entity.HeadPosition
                : entity.HeadPosition - new Vector3(0, 1.2f, 0);
        }
    }
}
