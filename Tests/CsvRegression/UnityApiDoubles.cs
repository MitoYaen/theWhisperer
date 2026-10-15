// Test doubles for standalone C# compilation ONLY. These are not a Unity runtime.
using System;
namespace UnityEngine
{
    public class Object { }
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() { return new T(); }
        public static void DestroyImmediate(Object value) { }
    }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    public class TextAsset : Object { public string text; }
    public struct Vector2 { }
    public static class Debug { public static void Log(object value) { Console.WriteLine(value); } }
    public static class GUI { public static bool enabled; }
    public static class GUILayout
    {
        public static void Label(string value, object style) { }
        public static bool Button(string value, params object[] options) { return false; }
        public static object Width(int value) { return null; }
        public static object MinWidth(int value) { return null; }
    }
}
namespace UnityEditor
{
    using UnityEngine;
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItem : Attribute { public MenuItem(string value) { } }
    public class EditorWindow : ScriptableObject
    {
        public static void GetWindow(Type type, bool utility, string title) { }
    }
    public static class EditorStyles { public static readonly object boldLabel = null; }
    public static class EditorGUILayout
    {
        public static void Space() { }
        public static void BeginHorizontal() { }
        public static void EndHorizontal() { }
        public static Object ObjectField(string label, Object value, Type type, bool allow) { return value; }
        public static string TextField(string label, string value) { return value; }
        public static void LabelField(string label, params object[] options) { }
        public static bool Toggle(string label, bool value) { return value; }
        public static bool Foldout(bool value, string label) { return value; }
        public static Vector2 BeginScrollView(Vector2 value) { return value; }
        public static void EndScrollView() { }
    }
    public static class Undo
    {
        public static int RecordCalls;
        public static event Action undoRedoPerformed;
        public static void SimulateUndoRedo() { undoRedoPerformed?.Invoke(); }
        public static void RecordObject(Object value, string name) { RecordCalls++; }
    }
    public static class EditorUtility
    {
        public static int DirtyCalls;
        public static string OpenFilePanel(string title, string directory, string extension) { return ""; }
        public static string SaveFilePanel(string title, string directory, string name, string extension) { return ""; }
        public static bool DisplayDialog(string title, string message, string ok) { return true; }
        public static void SetDirty(Object value) { DirtyCalls++; }
    }
    public static class AssetDatabase
    {
        public static int SaveCalls;
        public static string GetAssetPath(Object value) { return ""; }
        public static void SaveAssets() { SaveCalls++; }
    }
}
