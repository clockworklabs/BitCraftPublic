using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace BitCraft.Tools.VendorPatches
{
    /// <summary>
    /// Applies / verifies BitCraft's modifications to third-party (Asset Store) packages, stored as patches in
    /// OpenSource/VendorPatches (see its README). Import each package at the version listed in manifest.json,
    /// then run Tools ▸ Vendor Patches ▸ Apply All. Requires git on the PATH (patches are applied with git apply).
    /// </summary>
    public static class VendorPatchesMenu
    {
        private const string PatchDir = "OpenSource/VendorPatches";

        [Serializable] private class Derivative { public string target; public string source; }
        [Serializable] private class Package { public string name; public string folder; public string vendor; public string caveat; public Derivative[] derivatives; }
        [Serializable] private class Manifest { public Package[] packages; }

        private enum State { NotInstalled, Applied, NotApplied, Conflict }

        [MenuItem("Tools/Vendor Patches/Verify")]
        public static void Verify()
        {
            var report = new StringBuilder();
            foreach (var pkg in LoadManifest())
            {
                var state = GetState(pkg, out var detail);
                report.AppendLine($"{pkg.name}: {Describe(state)}{(string.IsNullOrEmpty(detail) ? "" : "\n    " + detail.Trim().Replace("\n", "\n    "))}");
            }

            Debug.Log("[VendorPatches] Verify\n" + report);
            EditorUtility.DisplayDialog("Vendor Patches", report.ToString(), "OK");
        }

        [MenuItem("Tools/Vendor Patches/Apply All")]
        public static void ApplyAll()
        {
            var report = new StringBuilder();
            foreach (var pkg in LoadManifest())
            {
                var state = GetState(pkg, out _);
                if (state != State.NotApplied)
                {
                    report.AppendLine($"{pkg.name}: {Describe(state)}, skipped");
                    continue;
                }

                // Derivatives are patches from the pristine source file, so copy sources before patching them.
                foreach (var d in pkg.derivatives ?? Array.Empty<Derivative>())
                {
                    var target = Path.Combine(pkg.folder, d.target);
                    if (!File.Exists(target))
                    {
                        File.Copy(Path.Combine(pkg.folder, d.source), target);
                    }

                    // Restore our .meta so the derivative keeps the GUID our assets reference.
                    var meta = Path.Combine(PatchDir, "Meta", target + ".meta");
                    if (File.Exists(meta) && !File.Exists(target + ".meta"))
                    {
                        File.Copy(meta, target + ".meta");
                    }
                }

                foreach (var path in PatchedPaths(pkg))
                {
                    NormalizeLineEndings(path);
                }

                var ok = RunGit($"apply --whitespace=nowarn \"{PatchPath(pkg)}\"", out var output);
                report.AppendLine($"{pkg.name}: {(ok ? "applied" : "FAILED: " + output.Trim())}");
                if (!string.IsNullOrEmpty(pkg.caveat))
                {
                    report.AppendLine($"    note: {pkg.caveat}");
                }
            }

            AssetDatabase.Refresh();
            Debug.Log("[VendorPatches] Apply All\n" + report);
            EditorUtility.DisplayDialog("Vendor Patches", report.ToString(), "OK");
        }

        private static State GetState(Package pkg, out string detail)
        {
            detail = null;
            if (!Directory.Exists(pkg.folder))
            {
                return State.NotInstalled;
            }

            if (RunGit($"apply --reverse --check \"{PatchPath(pkg)}\"", out _))
            {
                return State.Applied;
            }

            var missingDerivatives = (pkg.derivatives ?? Array.Empty<Derivative>()).Any(d => !File.Exists(Path.Combine(pkg.folder, d.target)));
            if (missingDerivatives)
            {
                return State.NotApplied; // derivatives are created by Apply; the forward check needs them
            }

            if (RunGitOnNormalizedCopy(pkg, out detail))
            {
                return State.NotApplied;
            }

            return State.Conflict;
        }

        // Forward-check against LF-normalised copies without touching the project files.
        private static bool RunGitOnNormalizedCopy(Package pkg, out string output)
        {
            var tmp = Path.Combine(Path.GetTempPath(), "bitcraft-vendorpatch-" + Guid.NewGuid().ToString("N"));
            try
            {
                foreach (var path in PatchedPaths(pkg))
                {
                    if (!File.Exists(path))
                    {
                        continue;
                    }

                    var dst = Path.Combine(tmp, path);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    File.WriteAllBytes(dst, ToLf(File.ReadAllBytes(path)));
                }

                return RunGit($"apply --check \"{Path.GetFullPath(PatchPath(pkg))}\"", out output, tmp);
            }
            finally
            {
                if (Directory.Exists(tmp))
                {
                    Directory.Delete(tmp, true);
                }
            }
        }

        private static string Describe(State s) => s switch
        {
            State.NotInstalled => "package not installed",
            State.Applied => "applied, no drift",
            State.NotApplied => "not applied (run Apply All)",
            _ => "DRIFT: package version differs or files were edited; regenerate or apply by hand",
        };

        private static IEnumerable<string> PatchedPaths(Package pkg) =>
            File.ReadAllLines(PatchPath(pkg))
                .Where(l => l.StartsWith("+++ b/"))
                .Select(l => l.Substring("+++ b/".Length).TrimEnd('\t'));

        private static void NormalizeLineEndings(string path)
        {
            if (File.Exists(path))
            {
                var bytes = File.ReadAllBytes(path);
                var lf = ToLf(bytes);
                if (lf.Length != bytes.Length)
                {
                    File.WriteAllBytes(path, lf);
                }
            }
        }

        // Byte-level CRLF -> LF so encodings and byte-order marks are preserved exactly.
        private static byte[] ToLf(byte[] bytes)
        {
            var result = new List<byte>(bytes.Length);
            for (var i = 0; i < bytes.Length; i++)
            {
                if (bytes[i] == (byte)'\r' && i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n')
                {
                    continue;
                }

                result.Add(bytes[i]);
            }

            return result.ToArray();
        }

        private static string PatchPath(Package pkg) => Path.Combine(PatchDir, pkg.name + ".patch");

        private static Package[] LoadManifest()
        {
            var json = File.ReadAllText(Path.Combine(PatchDir, "manifest.json"));
            return JsonUtility.FromJson<Manifest>(json).packages;
        }

        private static bool RunGit(string args, out string output, string workingDirectory = null)
        {
            try
            {
                var psi = new ProcessStartInfo("git", args)
                {
                    WorkingDirectory = workingDirectory ?? Directory.GetCurrentDirectory(),
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using var p = Process.Start(psi);
                output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode == 0;
            }
            catch (Exception e)
            {
                output = "git is required on the PATH to apply vendor patches: " + e.Message;
                return false;
            }
        }
    }
}
