using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

class PatchManaged
{
    static void Main(string[] args)
    {
        if (args.Length < 1) { Console.WriteLine("Usage: PatchManaged <ManagedDir>"); return; }
        string managedDir = args[0];
        string stubsPath = Path.Combine(managedDir, "AndroidStubs.dll");
        string modPath   = Path.Combine(managedDir, "TempleRunPCMod.dll");
        string fpPath    = Path.Combine(managedDir, "Assembly-CSharp-firstpass.dll");
        string acPath    = Path.Combine(managedDir, "Assembly-CSharp.dll");

        var stubsAsm = AssemblyFactory.GetAssembly(stubsPath);
        var modAsm   = AssemblyFactory.GetAssembly(modPath);

        PatchAssemblyAndroidRefs(fpPath, stubsAsm, true);
        PatchAssemblyAndroidRefs(acPath, stubsAsm, false);
        InjectPCModHooks(acPath, modAsm);
        Console.WriteLine("Patched Managed DLLs successfully!");
    }

    static void PatchAssemblyAndroidRefs(string dllPath, AssemblyDefinition stubsAsm, bool firstpass)
    {
        var asm = AssemblyFactory.GetAssembly(dllPath);
        var stubScope = new AssemblyNameReference(
            stubsAsm.Name.Name,
            stubsAsm.Name.Culture,
            stubsAsm.Name.Version);
        asm.MainModule.AssemblyReferences.Add(stubScope);

        var moveTypes = new HashSet<string> {
            "UnityEngine.AndroidJavaClass",
            "UnityEngine.AndroidJavaObject",
            "UnityEngine.AndroidJNI",
            "UnityEngine.AndroidJNIHelper",
            "UnityEngine.jvalue",
            "UnityEngine.TouchScreenKeyboard",
            "UnityEngine.TouchScreenKeyboardType"
        };

        var scopeFld = typeof(TypeReference).GetField("m_scope", BindingFlags.NonPublic | BindingFlags.Instance);
        int redirected = 0;
        foreach (TypeReference tr in asm.MainModule.TypeReferences)
        {
            if (moveTypes.Contains(tr.FullName))
            {
                scopeFld.SetValue(tr, stubScope);
                redirected++;
            }
        }

        // Safely short-circuit static constructors on Android-only native plugin wrappers
        var androidStaticClasses = new HashSet<string> {
            "EtceteraAndroid", "FacebookAndroid", "TwitterAndroid", "FlurryAndroid",
            "GameCircle", "W3iAndroid", "AmazonIAP",
            "Unibill.Impl.RawGooglePlayInterface", "Unibill.Impl.RawAmazonAppStoreBillingInterface",
            "Unibill.Impl.RawSamsungAppsBillingInterface"
        };
        int stripped = 0;
        foreach (TypeDefinition td in asm.MainModule.Types)
        {
            if (androidStaticClasses.Contains(td.FullName) || androidStaticClasses.Contains(td.Name))
            {
                foreach (MethodDefinition m in td.Methods)
                {
                    if (m.Name == ".cctor" && m.Body != null)
                    {
                        var il = m.Body.CilWorker;
                        m.Body.Instructions.Clear();
                        m.Body.ExceptionHandlers.Clear();
                        m.Body.Variables.Clear();
                        il.Append(il.Create(OpCodes.Ret));
                        stripped++;
                    }
                }
            }
        }

        AssemblyFactory.SaveAssembly(asm, dllPath);
        Console.WriteLine("  " + Path.GetFileName(dllPath) + ": redirected=" + redirected + ", stripped_cctor=" + stripped);
    }

    static MethodDefinition FindMethod(TypeDefinition td, string name)
    {
        foreach (MethodDefinition m in td.Methods) if (m.Name == name) return m;
        return null;
    }

    static void InjectPCModHooks(string acPath, AssemblyDefinition modAsm)
    {
        var asm = AssemblyFactory.GetAssembly(acPath);
        TypeDefinition bootType = null;
        foreach (TypeDefinition td in modAsm.MainModule.Types) if (td.Name == "Bootstrap") { bootType = td; break; }

        var mInit = asm.MainModule.Import(FindMethod(bootType, "Init"));
        var mCtrlUpd = asm.MainModule.Import(FindMethod(bootType, "OnControllerUpdate"));
        var mHandlePC = asm.MainModule.Import(FindMethod(bootType, "HandlePCInput"));
        var mMainMenuUpd = asm.MainModule.Import(FindMethod(bootType, "OnMainMenuUpdate"));
        var mMobileAct = asm.MainModule.Import(FindMethod(bootType, "OnMobileOnlyAction"));
        var mBlockNGUI = asm.MainModule.Import(FindMethod(bootType, "ShouldBlockNGUI"));
        var mBlockCam = asm.MainModule.Import(FindMethod(bootType, "ShouldBlockGameCamera"));
        var mBeforeKill = asm.MainModule.Import(FindMethod(bootType, "OnBeforePlayerKill"));
        var mBeforeStumble = asm.MainModule.Import(FindMethod(bootType, "OnBeforePlayerStumble"));
        var mBeforeEndGame = asm.MainModule.Import(FindMethod(bootType, "OnBeforeEndGame"));
        var mRecPath = asm.MainModule.Import(FindMethod(bootType, "GetRecordFilePath"));
        var mAltRecPath = asm.MainModule.Import(FindMethod(bootType, "GetAltRecordFilePath"));
        var mDummyPath = asm.MainModule.Import(FindMethod(bootType, "GetDummyFilePath"));
        var mSavedPath = asm.MainModule.Import(FindMethod(bootType, "GetSavedGamePath"));

        foreach (TypeDefinition td in asm.MainModule.Types)
        {
            if (td.Name == "GameController")
            {
                var startM = FindMethod(td, "Start");
                if (startM != null && startM.Body != null)
                {
                    var il = startM.Body.CilWorker;
                    var first = startM.Body.Instructions[0];
                    il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(first, il.Create(OpCodes.Call, mInit));
                    Console.WriteLine("  Hooked GameController::Start -> Bootstrap.Init");
                }
                var updM = FindMethod(td, "Update");
                if (updM != null && updM.Body != null)
                {
                    var il = updM.Body.CilWorker;
                    var first = updM.Body.Instructions[0];
                    il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(first, il.Create(OpCodes.Call, mCtrlUpd));
                    Console.WriteLine("  Hooked GameController::Update -> Bootstrap.OnControllerUpdate");
                }
                var endM = FindMethod(td, "EndGame");
                if (endM != null && endM.Body != null)
                {
                    var il = endM.Body.CilWorker;
                    var first = endM.Body.Instructions[0];
                    il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(first, il.Create(OpCodes.Call, mBeforeEndGame));
                    il.InsertBefore(first, il.Create(OpCodes.Brfalse, first));
                    il.InsertBefore(first, il.Create(OpCodes.Ret));
                    Console.WriteLine("  Guarded GameController::EndGame -> Bootstrap.OnBeforeEndGame");
                }
            }
            else if (td.Name == "PCInput")
            {
                var updM = FindMethod(td, "Update");
                if (updM != null && updM.Body != null)
                {
                    var il = updM.Body.CilWorker;
                    updM.Body.Instructions.Clear();
                    updM.Body.ExceptionHandlers.Clear();
                    updM.Body.Variables.Clear();
                    il.Append(il.Create(OpCodes.Ldarg_0));
                    il.Append(il.Create(OpCodes.Call, mHandlePC));
                    il.Append(il.Create(OpCodes.Ret));
                    Console.WriteLine("  Replaced PCInput::Update -> Bootstrap.HandlePCInput");
                }
            }
            else if (td.Name == "MainMenu")
            {
                var updM = FindMethod(td, "Update");
                if (updM != null && updM.Body != null)
                {
                    var il = updM.Body.CilWorker;
                    updM.Body.Instructions.Clear();
                    updM.Body.ExceptionHandlers.Clear();
                    updM.Body.Variables.Clear();
                    il.Append(il.Create(OpCodes.Ldarg_0));
                    il.Append(il.Create(OpCodes.Call, mMainMenuUpd));
                    il.Append(il.Create(OpCodes.Ret));
                    Console.WriteLine("  Replaced MainMenu::Update -> Bootstrap.OnMainMenuUpdate");
                }
            }
            else if (td.Name == "UICamera")
            {
                var updM = FindMethod(td, "Update");
                if (updM != null && updM.Body != null)
                {
                    var il = updM.Body.CilWorker;
                    var first = updM.Body.Instructions[0];
                    il.InsertBefore(first, il.Create(OpCodes.Call, mBlockNGUI));
                    il.InsertBefore(first, il.Create(OpCodes.Brfalse, first));
                    il.InsertBefore(first, il.Create(OpCodes.Ret));
                    Console.WriteLine("  Guarded UICamera::Update -> Bootstrap.ShouldBlockNGUI");
                }
            }
            else if (td.Name == "GameCamera")
            {
                var updM = FindMethod(td, "Update");
                if (updM != null && updM.Body != null)
                {
                    var il = updM.Body.CilWorker;
                    var first = updM.Body.Instructions[0];
                    il.InsertBefore(first, il.Create(OpCodes.Call, mBlockCam));
                    il.InsertBefore(first, il.Create(OpCodes.Brfalse, first));
                    il.InsertBefore(first, il.Create(OpCodes.Ret));
                    Console.WriteLine("  Guarded GameCamera::Update -> Bootstrap.ShouldBlockGameCamera");
                }
            }
            else if (td.Name == "CharacterPlayer")
            {
                var killM = FindMethod(td, "Kill");
                if (killM != null && killM.Body != null)
                {
                    var il = killM.Body.CilWorker;
                    var first = killM.Body.Instructions[0];
                    il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
                    il.InsertBefore(first, il.Create(OpCodes.Call, mBeforeKill));
                    il.InsertBefore(first, il.Create(OpCodes.Brtrue, first));
                    il.InsertBefore(first, il.Create(OpCodes.Ret));
                    Console.WriteLine("  Guarded CharacterPlayer::Kill -> Bootstrap.OnBeforePlayerKill");
                }
                var stumM = FindMethod(td, "Stumble");
                if (stumM != null && stumM.Body != null)
                {
                    var il = stumM.Body.CilWorker;
                    var first = stumM.Body.Instructions[0];
                    il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(first, il.Create(OpCodes.Call, mBeforeStumble));
                    il.InsertBefore(first, il.Create(OpCodes.Brtrue, first));
                    il.InsertBefore(first, il.Create(OpCodes.Ret));
                    Console.WriteLine("  Guarded CharacterPlayer::Stumble -> Bootstrap.OnBeforePlayerStumble");
                }
            }
            else if (td.Name == "RecordManager")
            {
                ReplaceInstanceStringGetter(td, "GetFileName", mRecPath);
                ReplaceInstanceStringGetter(td, "GetAltFileName", mAltRecPath);
                ReplaceStaticStringGetter(td, "GetDummyFileName", mDummyPath);
            }
            else if (td.Name == "SavedGame")
            {
                ReplaceStaticStringGetter(td, "SavedFilePath", mSavedPath);
            }
            else if (td.Name == "EndGameUI")
            {
                ReplaceWithMobileAction(td, "OnStatsButton", "EndGameStats", mMobileAct);
                ReplaceWithMobileAction(td, "TweetButtonClicked", "EndGameTweet", mMobileAct);
            }
            else if (td.Name == "StatsGUI")
            {
                ReplaceWithMobileAction(td, "OnStatsButton", "StatsLeaderboard", mMobileAct);
            }
            else if (td.Name == "ObjectivesGUI")
            {
                ReplaceWithMobileAction(td, "OnStatsButton", "ObjectivesAchievements", mMobileAct);
            }
        }
        AssemblyFactory.SaveAssembly(asm, acPath);
    }

    static void ReplaceInstanceStringGetter(TypeDefinition td, string methodName, MethodReference target)
    {
        var m = FindMethod(td, methodName);
        if (m != null && m.Body != null)
        {
            var il = m.Body.CilWorker;
            m.Body.Instructions.Clear();
            m.Body.ExceptionHandlers.Clear();
            m.Body.Variables.Clear();
            il.Append(il.Create(OpCodes.Ldarg_0));
            il.Append(il.Create(OpCodes.Call, target));
            il.Append(il.Create(OpCodes.Ret));
            Console.WriteLine("  Redirected " + td.Name + "::" + methodName + " -> portable saves\\");
        }
    }

    static void ReplaceStaticStringGetter(TypeDefinition td, string methodName, MethodReference target)
    {
        var m = FindMethod(td, methodName);
        if (m != null && m.Body != null)
        {
            var il = m.Body.CilWorker;
            m.Body.Instructions.Clear();
            m.Body.ExceptionHandlers.Clear();
            m.Body.Variables.Clear();
            il.Append(il.Create(OpCodes.Call, target));
            il.Append(il.Create(OpCodes.Ret));
            Console.WriteLine("  Redirected " + td.Name + "::" + methodName + " -> portable saves\\");
        }
    }

    static void ReplaceWithMobileAction(TypeDefinition td, string methodName, string actionTag, MethodReference target)
    {
        var m = FindMethod(td, methodName);
        if (m != null && m.Body != null)
        {
            var il = m.Body.CilWorker;
            m.Body.Instructions.Clear();
            m.Body.ExceptionHandlers.Clear();
            m.Body.Variables.Clear();
            il.Append(il.Create(OpCodes.Ldstr, actionTag));
            il.Append(il.Create(OpCodes.Call, target));
            il.Append(il.Create(OpCodes.Ret));
            Console.WriteLine("  Replaced " + td.Name + "::" + methodName + " -> Bootstrap.OnMobileOnlyAction(" + actionTag + ")");
        }
    }
}
