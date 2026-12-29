using CylinderShooter.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Tests
{
    public sealed class LevelDebuggerWindowTests
    {
        [Test]
        public void Window_BuildsAndHidesControlsOutsidePlayMode()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<StyleSheet>(ProjectPaths.LevelDebuggerStyle));
            var window = ScriptableObject.CreateInstance<LevelDebuggerWindow>();
            try
            {
                window.CreateGUI();
                var root = window.rootVisualElement;
                Assert.IsNotNull(root.Q<DirectorGraph>());
                Button skip = null;
                root.Query<Button>().ForEach(b => { if (b.text == "Skip stage") skip = b; });
                Assert.IsNotNull(skip);
                Assert.IsTrue(IsInsideHidden(skip), "No level is running, so the controls must be hidden.");

                var titles = new System.Collections.Generic.List<string>();
                root.Query<Label>(className: "section-title").ForEach(l => titles.Add(l.text));
                CollectionAssert.AreEqual(new[]
                {
                    "Jump to", "Director timeline", "Enemy spawning", "Stage and wave", "Run and time",
                    "Play a situation now", "Spawn a group now", "Log"
                }, titles, "Sections, top to bottom: Jump to sits at the top, beside the run's status.");
                bool restartWave = false;
                root.Query<Button>().ForEach(b => restartWave |= b.text == "Restart wave");
                Assert.IsTrue(restartWave);
            }
            finally
            {
                Object.DestroyImmediate(window);
            }
        }

        private static bool IsInsideHidden(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
                if (e.ClassListContains("hidden")) return true;
            return false;
        }
    }
}
