// Die Voxel-Befehle des Spiels (dieselben wie bei der Voxel Hand). Mod-Skripte bekommen VRage.Voxels nicht als Verweis,
// deshalb werden die öffentlichen Typen zur Laufzeit über ihren Namen angesprochen.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;

namespace SE2Grader;

internal static class Voxels
{
    private const byte Solid = 127;

    private static bool _tried;
    private static string _missing;
    private static Type _storageBase, _operationsBase, _fill, _cut, _box, _data, _flags, _material;
    private static ConstructorInfo _newBox, _newData;
    private static PropertyInfo _fillMaterial, _voxelSize, _storage, _storageSize, _materialIndex;
    private static List<MethodInfo> _entities;
    private static MethodInfo _centred, _read, _content, _materialAt, _dispose, _definitions;

    public static bool Ready()
    {
        if (_tried) return _missing == null;
        _tried = true;
        try { Resolve(); }
        catch (Exception e) { _missing = e.Message; }
        if (_missing != null) Grader.Say("Voxel-Befehle nicht gefunden, das Schild ebnet nicht: " + _missing);
        return _missing == null;
    }

    private static T Need<T>(T value, string what) where T : class => value ?? throw new Exception(what);

    private static void Resolve()
    {
        Assembly voxels = Need(AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VRage.Voxels"), "VRage.Voxels");
        Type Find(string name) => Need(voxels.GetType("Keen.VRage.Voxels." + name), name);

        _storageBase = Find("Components.VoxelStorageComponentBase");
        _operationsBase = Find("Components.VoxelOperationsComponent");
        _fill = Find("Storage.Operations.OperationFill");
        _cut = Find("Storage.Operations.OperationCutOut");
        _box = Find("Storage.Operations.ShapeBox");
        _material = Find("Definitions.VoxelMaterialDefinition");
        Type storage = Find("Storage.IStorage");

        _newBox = Need(_box.GetConstructor(new[] { typeof(Vector3) }), "ShapeBox()");
        _fillMaterial = Need(_fill.GetProperty("MaterialToPaint"), "MaterialToPaint");
        _voxelSize = Need(_storageBase.GetProperty("VoxelSize"), "VoxelSize");
        _storage = Need(_storageBase.GetProperty("Storage"), "Storage");
        _storageSize = Need(storage.GetProperty("Size"), "Size");
        _materialIndex = Need(_material.GetProperty("Index"), "Index");
        _centred = Need(_storageBase.GetMethod("ComputeCenteredTransform"), "ComputeCenteredTransform");

        _read = Need(_storageBase.GetMethods().FirstOrDefault(m => m.Name == "ReadRange" && m.GetParameters().Length == 6), "ReadRange");
        ParameterInfo[] read = _read.GetParameters();
        _data = read[0].ParameterType.IsByRef ? read[0].ParameterType.GetElementType() : read[0].ParameterType;
        _flags = read[1].ParameterType;
        _newData = Need(_data.GetConstructor(new[] { typeof(Vector3I), _flags, typeof(bool), typeof(string) }), "StorageData()");
        _content = Need(_data.GetMethod("Content", new[] { typeof(int) }), "Content");
        _materialAt = Need(_data.GetMethod("Material", new[] { typeof(int) }), "Material");
        _dispose = _data.GetMethod("Dispose", Type.EmptyTypes);

        MethodInfo entities = Need(typeof(Session).GetMethods().FirstOrDefault(m => m.Name == "GetEntitiesOfType" && m.IsGenericMethodDefinition
            && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 0), "GetEntitiesOfType");
        // Planeten und Asteroiden: über ihre Physik und über ihre Voxel-Befehle gesucht.
        Type gameOperations = typeof(CubeGridComponent).Assembly.GetType("Keen.Game2.Simulation.WorldObjects.Voxels.VoxelOperationsComponent");
        _entities = new List<MethodInfo>();
        foreach (Type t in new[] { Find("Components.VoxelPhysicsComponent"), gameOperations, _operationsBase })
            if (t != null) _entities.Add(entities.MakeGenericMethod(t));
        _definitions = Need(typeof(DefinitionManager).GetMethods().FirstOrDefault(m => m.Name == "GetDefinitionsOfType"
            && m.IsGenericMethodDefinition && m.GetParameters().Length == 0), "GetDefinitionsOfType").MakeGenericMethod(_material);
    }

    /// Füllt unter der Ebene auf und trägt darüber ab. half: halbe Breite (X) und halbe Länge (Z).
    public static bool Level(Session session, Vector3D onPlane, Quaternion orientation, Vector3 up, Vector3 half, float cutHeight, float fillDepth)
    {
        if (session == null || !Ready()) return false;
        var bodies = new HashSet<object>();
        foreach (MethodInfo find in _entities)
            foreach (object found in (IEnumerable)find.Invoke(session, null)) bodies.Add(found);
        foreach (object item in bodies)
        {
            Component storage = null, operations = null;
            foreach (Component c in ((Entity)item).Components)
            {
                if (_storageBase.IsInstanceOfType(c)) storage = c;
                else if (_operationsBase.IsInstanceOfType(c)) operations = c;
            }
            if (storage == null || operations == null || _storage.GetValue(storage) == null) continue;
            // Nur der Körper, der unter der Ebene wirklich Boden hat.
            if (Ground(storage, onPlane, up) is not { } material) continue;

            object fill = Activator.CreateInstance(_fill);
            _fillMaterial.SetValue(fill, material);
            Apply(operations, fill, new Vector3(half.X, fillDepth / 2, half.Z), new WorldTransform(onPlane + up * (-fillDepth / 2), orientation));
            Apply(operations, Activator.CreateInstance(_cut), new Vector3(half.X, cutHeight / 2, half.Z), new WorldTransform(onPlane + up * (cutHeight / 2), orientation));
            return true;
        }
        return false;
    }

    /// Der Befehl des Spiels. Hat die Komponente eine eigene Fassung (mit Schutzzonen-Prüfung), gilt diese.
    internal static MethodInfo Operator(Type component, Type operation)
    {
        for (Type t = component; t != null; t = t.BaseType)
        {
            MethodInfo m = t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .FirstOrDefault(x => x.Name == "ApplyVoxelOperator" && x.IsGenericMethodDefinition && x.GetParameters().Length == 3);
            if (m != null) return m.MakeGenericMethod(operation, _box);
        }
        throw new Exception("ApplyVoxelOperator");
    }

    private static void Apply(Component operations, object operation, Vector3 halfExtents, WorldTransform at) =>
        Operator(operations.GetType(), operation.GetType()).Invoke(operations, new[] { operation, _newBox.Invoke(new object[] { halfExtents }), at });

    /// Material des festen Bodens unter der Ebene, null ohne Boden.
    private static object Ground(Component storage, Vector3D onPlane, Vector3 up)
    {
        var origin = (WorldTransform)_centred.Invoke(storage, null);
        float voxel = (float)_voxelSize.GetValue(storage);
        var size = (Vector3I)_storageSize.GetValue(_storage.GetValue(storage));
        foreach (float depth in new[] { 0.5f, 1f, 2f, 4f, 8f, 16f })
        {
            Vector3D p = WorldTransform.TransformInv(onPlane + up * -depth, origin) / voxel;
            if (p.X < 0 || p.Y < 0 || p.Z < 0 || p.X >= size.X || p.Y >= size.Y || p.Z >= size.Z) return null;
            var cell = new Vector3I((int)p.X, (int)p.Y, (int)p.Z);
            object both = Enum.Parse(_flags, "ContentAndMaterial");
            object[] args = { _newData.Invoke(new[] { Vector3I.One, both, true, "SE2Grader" }), both, 0, cell, cell, false };
            try
            {
                _read.Invoke(storage, args);
                if ((byte)_content.Invoke(args[0], new object[] { 0 }) < Solid) continue;
                return ByIndex((byte)_materialAt.Invoke(args[0], new object[] { 0 }));
            }
            finally { _dispose?.Invoke(args[0], null); }
        }
        return null;
    }

    private static readonly Dictionary<byte, object> Materials = new();

    private static object ByIndex(byte index)
    {
        if (Materials.TryGetValue(index, out object known)) return known;
        foreach (object m in (IEnumerable)_definitions.Invoke(Singleton<DefinitionManager>.Instance, null))
            if ((byte)_materialIndex.GetValue(m) == index) return Materials[index] = m;
        return null;
    }
}
