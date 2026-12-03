namespace ZenExternal.Game;

/// <summary>
/// Offsets for version-a6be0dc9d0dd480e (dumped 19:53 01/12/2026 with RbxDumperV2 2.2.5).
/// Every value here was validated live against a running client: the pointer chains,
/// the instance layout, the CFrame layout and the view matrix convention.
/// </summary>
public static class Offsets
{
    // module globals (module base + offset)
    public const ulong VisualEngine = 0x8A07518;   // *VisualEngine
    public const ulong FakeDataModel = 0x8F64F10;  // legacy route, kept as fallback

    public static class VisualEngineFields
    {
        public const ulong FakeDataModel = 0xAF0;
        public const ulong ViewMatrix = 0x1B0;
        public const ulong RenderView = 0xC50;
        public const ulong Dimensions = 0xB10;
    }

    public static class FakeDataModelFields
    {
        public const ulong RealDataModel = 0x1F8;
    }

    public static class DataModel
    {
        public const ulong Workspace = 0x168;
        public const ulong ScriptContext = 0x440;
        public const ulong PlaceVersion = 0x1BC;
        public const ulong PrimitiveCount = 0x1A5;
    }

    public static class Workspace
    {
        public const ulong World = 0x408;
        public const ulong CurrentCamera = 0x4A8;
        public const ulong DistributedGameTime = 0x4C8;
    }

    public static class Instance
    {
        public const ulong Parent = 0x60;
        public const ulong Name = 0x68;             // *std::string
        public const ulong Children = 0x70;         // *vector, 16 byte stride
        public const ulong ClassDescriptor = 0x18;  // *descriptor, std::string at +8
        public const int ChildrenStride = 16;
    }

    public static class Camera
    {
        // dumper reports Position/Rotation as 0x0 (failed resolve). verified live:
        public const ulong Rotation = 0xC0;         // 3x3 row major, columns = right/up/-forward
        public const ulong Position = 0xE4;         // right after the rotation
        public const ulong RotationRender = 0x17C;  // second copy (renderer)
        public const ulong RotationRender2 = 0x23C; // third copy (last cframe)
        public const ulong CameraType = 0x120;
        public const ulong FieldOfView = 0x128;
        public const ulong Viewport = 0x284;
        public const ulong ViewportSize = 0x2C4;
        public const ulong CameraSubject = 0xB0;
        public const ulong ImagePlaneDepth = 0x2D4;
    }

    public static class Humanoid
    {
        public const ulong DisplayName = 0xA0;
        public const ulong Health = 0x184;
        public const ulong MaxHealth = 0x1A0;
        public const ulong RigType = 0x1B8;
        public const ulong WalkSpeed = 0x1C8;
        public const ulong JumpPower = 0x19C;
        public const ulong HipHeight = 0x1A8;
        public const ulong HumanoidRootPart = 0x460;
        public const ulong MoveDirection = 0x134;
        public const ulong CameraOffset = 0x110;
    }

    public static class BasePart
    {
        public const ulong Primitive = 0x178;
        public const ulong Transparency = 0x118;
        public const ulong Color3 = 0x11C;
        public const ulong Reflectance = 0xF4;
        public const ulong Shape = 0x1C0;
    }

    public static class Primitive
    {
        public const ulong Rotation = 0xB0;
        public const ulong Position = 0xD4;
        public const ulong Size = 0x1C4;
        public const ulong AssemblyLinearVelocity = 0xE0;
        public const ulong Owner = 0x220;
        public const ulong Material = 0x256;
        public const ulong Flags = 0x1BE;
    }

    public static class Player
    {
        public const ulong UserId = 0xB8;
        public const ulong LocalPlayer = 0x118;
        public const ulong DisplayName = 0x120;
        public const ulong ModelInstance = 0x2C0;
        public const ulong Team = 0x300;
        public const ulong Mouse = 0x1330;
    }

    public static class Model
    {
        public const ulong PrimaryPart = 0x248;
        public const ulong Scale = 0x134;
    }
}
