using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace BitCraft.Multiplatform
{
    internal static class API
    {
        public static void StartProcess(string exePath)
        {
            //IL2CPP doesn't support System.Diagnostics.Process :/
#if UNITY_STANDALONE_WIN
            PROCESS_INFORMATION pi = new PROCESS_INFORMATION();
            STARTUPINFO si = new STARTUPINFO();
            CreateProcess(exePath, "", IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, null, ref si, out pi);
#else
            posix_spawn(out int _, exePath, IntPtr.Zero, IntPtr.Zero, null, null);
#endif
        }

        public static void OpenUrlInBrowser(string url)
        {
            //IL2CPP doesn't support System.Diagnostics.Process :/
#if UNITY_STANDALONE_WIN
            ShellExecute(IntPtr.Zero, "open", url, null, null, 1);
#else
            //system($"xdg-open {url}"); //Linux
            system($"open {url}"); //Mac
#endif
        }

#if UNITY_STANDALONE_WIN //WinAPI
        //https://stackoverflow.com/questions/14308836/process-arguments-in-createprocess
        struct PROCESS_INFORMATION
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public uint dwProcessId;
            public uint dwThreadId;
        }

        struct STARTUPINFO
        {
            public uint cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public uint dwX;
            public uint dwY;
            public uint dwXSize;
            public uint dwYSize;
            public uint dwXCountChars;
            public uint dwYCountChars;
            public uint dwFillAttribute;
            public uint dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        struct SECURITY_ATTRIBUTES
        {
            public int length;
            public IntPtr lpSecurityDescriptor;
            public bool bInheritHandle;
        }

        [DllImport("Kernel32.dll")]
        private static extern bool CreateProcess(string lpApplicationName, string lpCommandLine, IntPtr lpProcessAttributes, IntPtr lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags, IntPtr lpEnvironment, string lpCurrentDirectory, ref STARTUPINFO lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("Shell32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr ShellExecute(IntPtr hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

#else //POSIX
        struct PosixSpawnFileActionsT
        {
            public int allocated;
            public int used;
            public IntPtr actions;
            public ulong pad1;
            public ulong pad2;
        }

        struct PosixSpawnAttrT
        {
            public short flags;
            public int pgrp;
            public SigsetT sd;
            public SigsetT ss;
            public SchedParam sp;
            public int policy;
            public ulong pad1;
            public ulong pad2;
        }

        [StructLayout(LayoutKind.Auto, Size = 128)]
        struct SigsetT
        {
        }

        struct SchedParam
        {
            public int priority;
        }

        [DllImport("libc", SetLastError = true)]
        private static extern int posix_spawn(out int pid, string path, IntPtr file_actions, IntPtr attrp, string[] argv, string[] envp);
        //private static extern int posix_spawn(out int pid, string path, ref PosixSpawnFileActionsT file_actions, ref PosixSpawnAttrT attrp, string[] argv, string[] envp);

        [DllImport("libc", SetLastError = true)]
        private static extern int system(string command);
#endif
    }
}