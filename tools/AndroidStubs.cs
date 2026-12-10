using System;
using System.Runtime.InteropServices;

namespace UnityEngine
{
    [StructLayout(LayoutKind.Explicit)]
    public struct jvalue
    {
        [FieldOffset(0)] public bool z;
        [FieldOffset(0)] public sbyte b;
        [FieldOffset(0)] public char c;
        [FieldOffset(0)] public short s;
        [FieldOffset(0)] public int i;
        [FieldOffset(0)] public long j;
        [FieldOffset(0)] public float f;
        [FieldOffset(0)] public double d;
        [FieldOffset(0)] public IntPtr l;
    }

    public class AndroidJavaObject : IDisposable
    {
        public AndroidJavaObject() {}
        public AndroidJavaObject(string className, params object[] args) {}

        public void Dispose() {}
        public IntPtr GetRawObject() { return IntPtr.Zero; }
        public IntPtr GetRawClass()  { return IntPtr.Zero; }

        public void Call(string methodName, params object[] args) {}
        public void CallStatic(string methodName, params object[] args) {}
        public T Call<T>(string methodName, params object[] args) { return default(T); }
        public T CallStatic<T>(string methodName, params object[] args) { return default(T); }
        public T Get<T>(string fieldName) { return default(T); }
        public T GetStatic<T>(string fieldName) { return default(T); }
        public void Set<T>(string fieldName, T val) {}
        public void SetStatic<T>(string fieldName, T val) {}
    }

    public class AndroidJavaClass : AndroidJavaObject
    {
        public AndroidJavaClass(string className) : base(className) {}
    }

    public static class AndroidJNI
    {
        public static IntPtr GetMethodID(IntPtr clazz, string name, string sig) { return IntPtr.Zero; }
        public static IntPtr GetStaticMethodID(IntPtr clazz, string name, string sig) { return IntPtr.Zero; }
        public static IntPtr CallObjectMethod(IntPtr obj, IntPtr methodID, jvalue[] args) { return IntPtr.Zero; }
        public static void CallVoidMethod(IntPtr obj, IntPtr methodID, jvalue[] args) {}
        public static bool CallBooleanMethod(IntPtr obj, IntPtr methodID, jvalue[] args) { return false; }
        public static int CallIntMethod(IntPtr obj, IntPtr methodID, jvalue[] args) { return 0; }
        public static string CallStringMethod(IntPtr obj, IntPtr methodID, jvalue[] args) { return string.Empty; }
    }

    public static class AndroidJNIHelper
    {
        public static IntPtr GetMethodID(IntPtr javaClass, string methodName, string signature) { return IntPtr.Zero; }
        public static IntPtr GetMethodID(IntPtr javaClass, string methodName, string signature, bool isStatic) { return IntPtr.Zero; }
        public static jvalue[] CreateJNIArgArray(object[] args) { return new jvalue[0]; }
    }

    public enum TouchScreenKeyboardType
    {
        Default = 0,
        ASCIICapable = 1,
        NumbersAndPunctuation = 2,
        URL = 3,
        NumberPad = 4,
        PhonePad = 5,
        NamePhonePad = 6,
        EmailAddress = 7
    }

    public sealed class TouchScreenKeyboard
    {
        public bool active { get; set; }
        public bool done { get { return true; } }
        public bool wasCanceled { get { return false; } }
        public string text { get; set; }

        public static TouchScreenKeyboard Open(string text)
        {
            var kb = new TouchScreenKeyboard();
            kb.text = text ?? string.Empty;
            return kb;
        }
        public static TouchScreenKeyboard Open(string text, TouchScreenKeyboardType keyboardType)
        {
            return Open(text);
        }
    }
}
