using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using AuroraPatch;
using HarmonyLib;

// =====================================================================================
//  CommanderAlphaSort
//
//  Commanders window: inside every rank, list the commanders alphabetically by name.
//      vanilla : commanders under a rank are ordered by an internal score (bx.ad)
//      this mod: Naval, Ground Force, and Administrator commanders under a rank are
//                ordered A-Z by name; Scientists keep their vanilla order.
//
//  Only the ORDER of the commander entries in the left-hand tree changes. Ranks keep their
//  own order, nothing is renamed, and no game data is touched.
//
//  HOW THE GAME DOES IT (traced from Aurora 3.3.1, AuroraPatch checksum "9jXVI8")
//    the Commanders window refreshes its tree by calling aj.ck(TreeView)
//    aj.ck(TreeView)         clears the tree and calls aj.cj twice: once for active commanders
//                            (into tree.Nodes) and once for the "Retired / Died" node
//    aj.cj(TreeView, TreeNodeCollection, bool)   (the overload containing "Ground Force Commanders")
//                            builds   group node ("Naval Commanders", "Ground Force Commanders",
//                            "Administrators", "Scientists") -> rank node (Tag = b3) ->
//                            commander node (Tag = bx, text = bx.ba()).
//                            Commanders are sorted with LINQ by bx.ad, an int score.
//    bx.as (string)          the commander's name, e.g. "India Stelle"
//
//  WHAT THE MOD DOES
//    A postfix on aj.cj walks the nodes that aj.cj just added and, wherever a node's children
//    are all commanders, re-orders those children by bx.as (case-insensitive, stable).
//    Skips the "Scientists" group node when SortScientists is false.
//    Applies to active and retired commanders alike. The game's own code is not modified.
// =====================================================================================

namespace CommanderAlphaSort
{
    public class CommanderAlphaSort : AuroraPatch.Patch
    {
        // ------------------------------------------------------------------ Tuning knobs
        /// <summary>
        /// false : sort by the name exactly as shown ("India Stelle" -> sorted by first name).
        /// true  : sort by the last word of the name first ("Stelle, India"), then the full name.
        /// </summary>
        public static bool SortByLastName = false;

        /// <summary>
        /// false : leave the "Scientists" group in its vanilla order.
        /// true  : sort Scientists alphabetically like the other commander groups.
        /// </summary>
        public static bool SortScientists = false;

        // ------------------------------------------------------------------ Constants
        private const string VerifiedChecksumPrefix = "9jXVI8";
        private const string BuilderMarker = "Ground Force Commanders";
        private const string ScientistsGroupName = "Scientists";

        private const BindingFlags AllDeclared = BindingFlags.Instance | BindingFlags.Static |
                                                 BindingFlags.Public | BindingFlags.NonPublic |
                                                 BindingFlags.DeclaredOnly;

        // ------------------------------------------------------------------ Resolved members
        private static Type _commanderType;      // bx
        private static FieldInfo _commanderName; // bx.as
        private static Action<string> _logError;

        public override string Description =>
            "Commanders window: Naval, Ground Force, and Administrator commanders inside each rank are listed alphabetically by name (Scientists left in vanilla order).";

        public override IEnumerable<string> Dependencies => new List<string>();

        protected override void Loaded(Harmony harmony)
        {
            _logError = delegate (string s) { LogError(s); };

            string sum = AuroraChecksum;
            if (!string.IsNullOrEmpty(sum) &&
                !sum.StartsWith(VerifiedChecksumPrefix, StringComparison.Ordinal))
            {
                LogWarning("[CommanderAlphaSort] Aurora checksum '" + sum + "' differs from the build this mod " +
                           "was written against ('" + VerifiedChecksumPrefix + "'). Obfuscated names may have " +
                           "changed; the mod validates them and will refuse to apply if they did.");
            }

            Assembly aurora = AuroraAssembly;
            Type race = aurora.GetType("aj", true);
            _commanderType = aurora.GetType("bx", true);

            _commanderName = AccessTools.Field(_commanderType, "as");
            if (_commanderName == null || _commanderName.IsStatic || _commanderName.FieldType != typeof(string))
                throw new Exception("[CommanderAlphaSort] bx.as (commander name) is not an instance string field in " +
                                    "this Aurora build; mod NOT applied.");

            MethodBase builder = FindSingle(race, "cj", BuilderMarker);

            harmony.Patch(builder, null, new HarmonyMethod(typeof(CommanderAlphaSort).GetMethod(
                nameof(TreePostfix), BindingFlags.Static | BindingFlags.NonPublic)));

            LogInfo("[CommanderAlphaSort] Active. Commanders are sorted alphabetically within each rank (" +
                    (SortByLastName ? "by last name" : "by name as shown") +
                    "; Scientists sorted: " + SortScientists + ").");
        }

        // ------------------------------------------------------------------ Harmony postfix

        /// <summary>Runs after aj.cj filled a TreeNodeCollection; sorts every commander list it created.</summary>
        private static void TreePostfix(object[] __args)
        {
            try
            {
                if (__args == null) return;
                foreach (object arg in __args)
                {
                    TreeNodeCollection nodes = arg as TreeNodeCollection;
                    if (nodes == null) continue;

                    // snapshot: sorting only touches grandchildren, but be safe
                    List<TreeNode> top = new List<TreeNode>();
                    foreach (TreeNode n in nodes) top.Add(n);
                    foreach (TreeNode n in top) SortNode(n);
                }
            }
            catch (Exception ex)
            {
                if (_logError != null) _logError("[CommanderAlphaSort] TreePostfix failed: " + ex);
            }
        }

        /// <summary>If all children are commanders, sort them; otherwise descend into the children.</summary>
        private static void SortNode(TreeNode node)
        {
            if (node == null) return;

            if (!SortScientists && IsScientistsGroup(node)) return;

            int count = node.Nodes.Count;
            if (count == 0) return;

            bool allCommanders = true;
            foreach (TreeNode child in node.Nodes)
            {
                if (child.Tag == null || child.Tag.GetType() != _commanderType) { allCommanders = false; break; }
            }

            if (!allCommanders)
            {
                List<TreeNode> kids = new List<TreeNode>();
                foreach (TreeNode child in node.Nodes) kids.Add(child);
                foreach (TreeNode child in kids) SortNode(child);
                return;
            }

            if (count < 2) return;

            List<TreeNode> original = new List<TreeNode>();
            foreach (TreeNode child in node.Nodes) original.Add(child);

            TreeNode[] sorted = original
                .Select((n, i) => new { Node = n, Index = i })
                .OrderBy(x => PrimaryKey(x.Node), StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => FullName(x.Node), StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Index)
                .Select(x => x.Node)
                .ToArray();

            bool same = true;
            for (int i = 0; i < sorted.Length; i++)
            {
                if (!ReferenceEquals(sorted[i], original[i])) { same = false; break; }
            }
            if (same) return;

            node.Nodes.Clear();
            node.Nodes.AddRange(sorted);
        }

        private static bool IsScientistsGroup(TreeNode node)
        {
            return !string.IsNullOrEmpty(node.Text) &&
                   node.Text.Trim().StartsWith(ScientistsGroupName, StringComparison.OrdinalIgnoreCase);
        }

        private static string FullName(TreeNode node)
        {
            string name = null;
            try { name = _commanderName.GetValue(node.Tag) as string; } catch (Exception) { }
            return string.IsNullOrEmpty(name) ? (node.Text ?? string.Empty) : name.Trim();
        }

        private static string PrimaryKey(TreeNode node)
        {
            string name = FullName(node);
            if (!SortByLastName) return name;

            int space = name.LastIndexOf(' ');
            return space < 0 ? name : name.Substring(space + 1);
        }

        // ------------------------------------------------------------------ Helpers

        /// <summary>Finds the one method called 'name' on 'type' whose IL loads the string literal 'marker'.</summary>
        private static MethodBase FindSingle(Type type, string name, string marker)
        {
            List<MethodBase> found = new List<MethodBase>();
            foreach (MethodInfo m in type.GetMethods(AllDeclared))
            {
                if (m.Name != name || !ILLoadsString(m, marker)) continue;
                found.Add(m);
            }
            if (found.Count != 1)
                throw new Exception("[CommanderAlphaSort] Expected exactly one " + type.Name + "." + name +
                                    " containing \"" + marker + "\" but found " + found.Count +
                                    "; mod NOT applied.");
            return found[0];
        }

        private static bool ILLoadsString(MethodInfo method, string marker)
        {
            MethodBody body = method.GetMethodBody();
            if (body == null) return false;
            byte[] il = body.GetILAsByteArray();
            if (il == null) return false;

            for (int i = 0; i + 4 < il.Length; i++)
            {
                // ldstr <token>; user-string tokens have 0x70 as the high byte.
                if (il[i] != 0x72 || il[i + 4] != 0x70) continue;
                try
                {
                    int token = BitConverter.ToInt32(il, i + 1);
                    if (method.Module.ResolveString(token) == marker) return true;
                }
                catch (Exception)
                {
                    // not a real ldstr (operand bytes of another instruction) - ignore
                }
            }
            return false;
        }
    }
}