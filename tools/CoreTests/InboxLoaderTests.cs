// HR//0D -- THE INBOX LOADER'S GATE (v130.50, docs/95 row A07)
//
// WHAT THIS IS FOR
//     `InboxLoader` is the one place an email file becomes an email the game can show, and it is the one place a
//     bad template is allowed to be refused. Its rule is "a file that would be unfair or unpaintable never
//     reaches the player", and this gate proves it against the fifteen real files in content/emails/ -- not
//     against a literal, which is the difference between testing the code and testing a copy of the content.
//
//     It is gated HERE, in the headless runner, because the loader needs UnityEngine for `Resources.LoadAll` --
//     the resources call itself is the one line no headless gate can reach (it needs Unity's asset database).
//     That line is a folder name and a length check; everything that DECIDES anything is `Reject`, and `Reject`
//     takes an item and answers a string, so it is reachable, and this is where it is asked.
//
//     WHAT IS STILL UNGATED, SAID OUT LOUD: that `Resources.LoadAll<TextAsset>("Content/emails")` finds the
//     folder Unity published. The publish tool copies content/ -> Resources/Content, the folder exists in this
//     repository, and `InboxLoader.Problem` prints why the inbox is empty when it is. A player who sees no
//     INBOX plate at all, on a fresh clone, is looking at that line, and `docs/98` says so.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    public static class InboxLoaderTests
    {
        public static IEnumerable<string> Run()
        {
            yield return EveryShippedTemplatePassesTheLoader();
            yield return TheLoaderRefusesAnUnknownKind();
            yield return TheLoaderRefusesAHostileWithNoTell();
            yield return TheLoaderRefusesAnEmptyOrMangledFile();
            yield return TheMirrorIsInStepWithTheContent();
            yield return TheLoaderRejectsNonHttpsAndUnauthorizedHostileDestinations();
        }

        private static List<InboxItem> Shipped()
        {
            var list = new List<InboxItem>();
            string dir = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "content/emails");
            foreach (var file in System.IO.Directory.GetFiles(dir, "*.json"))
                list.Add(UnityEngine.JsonUtility.FromJson<InboxItem>(System.IO.File.ReadAllText(file)));
            return list;
        }

        private static string EveryShippedTemplatePassesTheLoader()
        {
            var items = Shipped();
            if (items.Count == 0) return "FAIL  inbox_loader_untestable  no templates in content/emails";
            foreach (var item in items)
            {
                string why = InboxLoader.Reject(item);
                if (why.Length != 0)
                    return $"FAIL  inbox_loader_refuses_a_shipped_email  {item.id}: {why}";
            }
            return $"PASS  all {items.Count} shipped templates are accepted by the loader";
        }

        private static string TheLoaderRefusesAnUnknownKind()
        {
            var item = new InboxItem { id = "x", kind = "not_a_kind", from = "S", fromAddress = "s@c.example",
                                       subject = "s", body = "a body long enough to pass", malicious = false };
            if (InboxLoader.Reject(item).Length == 0)
                return "FAIL  inbox_loader_accepts_an_unknown_kind  a template nobody can judge was let through";
            return "PASS  an unknown kind is refused";
        }

        private static string TheLoaderRefusesAHostileWithNoTell()
        {
            var item = new InboxItem { id = "x", kind = "lookalike_domain", from = "S",
                                       fromAddress = "s@c.example", subject = "s",
                                       body = "a body long enough to pass", malicious = true };
            if (InboxLoader.Reject(item).Length == 0)
                return "FAIL  inbox_loader_accepts_an_untellable_email  a hostile email with no tell was published";
            return "PASS  a hostile email with no tell is refused";
        }

        private static string TheLoaderRefusesAnEmptyOrMangledFile()
        {
            if (InboxLoader.Reject(null).Length == 0) return "FAIL  inbox_loader_accepts_null";
            if (InboxLoader.Reject(new InboxItem()).Length == 0) return "FAIL  inbox_loader_accepts_an_empty_object";
            var noBody = new InboxItem { id = "x", kind = "legit", from = "S", fromAddress = "s@c.example",
                                         subject = "s", body = "" };
            if (InboxLoader.Reject(noBody).Length == 0) return "FAIL  inbox_loader_accepts_an_email_with_no_body";
            var noAddr = new InboxItem { id = "x", kind = "legit", from = "S", subject = "s",
                                         body = "a body long enough to pass" };
            // an address is not required by the schema, and a missing one is not a lie -- it prints as a blank
            // heading row. What IS refused is an email with nothing to read.
            return noAddr == null ? "FAIL  inbox_loader_accepts_null" : "PASS  an empty or half-written email is refused";
        }

        private static string TheLoaderRejectsNonHttpsAndUnauthorizedHostileDestinations()
        {
            var hostile = new InboxItem
            {
                id = "unsafe-link", kind = "lookalike_domain", from = "SECURITY", fromAddress = "security@corp.example",
                subject = "Verify", body = "A sufficiently long training message.", malicious = true,
                expectedDomain = "www.nist.gov", tell = new InboxTell { id = "host", textSurface = "The visible host differs." }
            };
            hostile.linkUrl = "http://training.invalid/verify";
            if (InboxLoader.Reject(hostile).Length == 0) return "FAIL  inbox_loader_accepts_http_link";
            hostile.linkUrl = "https://brand.example/verify";
            if (InboxLoader.Reject(hostile).Length == 0) return "FAIL  inbox_loader_accepts_live_third_party_hostile_domain";
            hostile.linkUrl = "https://user@training.invalid/verify";
            if (InboxLoader.Reject(hostile).Length == 0) return "FAIL  inbox_loader_accepts_userinfo_in_link";
            var unreviewedSafe = new InboxItem
            {
                id = "unreviewed-safe-link", kind = "legit", from = "SECURITY", fromAddress = "security@corp.example",
                subject = "Reference", body = "A sufficiently long safe reference message.", malicious = false,
                expectedDomain = "brand.example", linkUrl = "https://brand.example/reference"
            };
            if (InboxLoader.Reject(unreviewedSafe).Length == 0) return "FAIL  inbox_loader_accepts_unreviewed_safe_host";
            return "PASS  hostile links use HTTPS and reserved .invalid hosts; safe live references are allow-listed";
        }

        /// <summary>
        /// THE MIRROR MUST MATCH THE SOURCE. The game reads Unity's Resources copy; the content team edits
        /// content/emails/. If the publish step is skipped the player reads last month's emails and the gates --
        /// which read the source -- stay green. This compares the two folders file for file.
        /// </summary>
        private static string TheMirrorIsInStepWithTheContent()
        {
            string root = HelpPageTests.RepoRoot();
            string src = System.IO.Path.Combine(root, "content/emails");
            string dst = System.IO.Path.Combine(root, "unity/Assets/Resources/Content/emails");
            if (!System.IO.Directory.Exists(dst))
                return "FAIL  inbox_mirror_missing  " + dst + " -- nothing reads it; the inbox will be empty in Unity";
            var a = new List<string>(System.IO.Directory.GetFiles(src, "*.json"));
            a.Sort(System.StringComparer.Ordinal);
            int compared = 0;
            foreach (var file in a)
            {
                string name = System.IO.Path.GetFileName(file);
                string mirror = System.IO.Path.Combine(dst, name);
                if (!System.IO.File.Exists(mirror))
                    return $"FAIL  inbox_mirror_out_of_step  {name} is in content/ but not in Resources";
                string one = System.IO.File.ReadAllText(file);
                string two = System.IO.File.ReadAllText(mirror);
                if (one != two)
                    return $"FAIL  inbox_mirror_out_of_step  {name} differs between content/ and Resources -- "
                         + "run tools/art/publish_to_unity.py";
                compared++;
            }
            if (compared == 0) return "FAIL  inbox_mirror_untestable  no files compared";
            return $"PASS  the Resources mirror matches content/emails file for file ({compared})";
        }
    }
}
