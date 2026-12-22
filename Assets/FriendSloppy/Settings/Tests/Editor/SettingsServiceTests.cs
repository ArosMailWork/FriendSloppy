using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Settings.Tests
{
    public class SettingsServiceTests
    {
        private const string P = "test_settings_";
        private readonly List<string> _ids = new List<string>();

        private SettingDef Slider(string name, Action<float> apply = null)
        {
            string id = P + name;
            _ids.Add(id);
            return new SettingDef { Id = id, Category = "TestCat", Type = SettingType.Slider, Default = 0.5f, Min = 0f, Max = 1f, Apply = apply };
        }

        [SetUp]
        public void SetUp() { foreach (string id in _ids) PlayerPrefs.DeleteKey("settings." + id); }

        [TearDown]
        public void TearDown()
        {
            foreach (string id in _ids)
            {
                SettingsService.Unregister(id);
                PlayerPrefs.DeleteKey("settings." + id);
            }
            _ids.Clear();
        }

        [Test]
        public void Register_UsesDefaultAndApplies()
        {
            float applied = -1f;
            SettingsService.Register(Slider("a", v => applied = v));
            Assert.AreEqual(0.5f, SettingsService.Get(P + "a"));
            Assert.AreEqual(0.5f, applied);
        }

        [Test]
        public void Set_ClampsAndRaisesChanged()
        {
            SettingsService.Register(Slider("b"));
            SettingDef changed = null;
            Action<SettingDef> handler = d => changed = d;
            SettingsService.Changed += handler;
            SettingsService.Set(P + "b", 5f);
            SettingsService.Changed -= handler;
            Assert.AreEqual(1f, SettingsService.Get(P + "b"));
            Assert.AreEqual(P + "b", changed.Id);
        }

        [Test]
        public void Reset_RestoresDefault()
        {
            SettingsService.Register(Slider("c"));
            SettingsService.Set(P + "c", 0.9f);
            SettingsService.Reset(P + "c");
            Assert.AreEqual(0.5f, SettingsService.Get(P + "c"));
        }

        [Test]
        public void ResetCategory_ResetsOnlyThatCategory()
        {
            SettingsService.Register(Slider("d"));
            SettingDef other = Slider("e");
            other.Category = "TestOther";
            SettingsService.Register(other);
            SettingsService.Set(P + "d", 0.9f);
            SettingsService.Set(P + "e", 0.9f);
            SettingsService.ResetCategory("TestCat");
            Assert.AreEqual(0.5f, SettingsService.Get(P + "d"));
            Assert.AreEqual(0.9f, SettingsService.Get(P + "e"));
        }

        [Test]
        public void SavedValue_IsLoadedOnRegister()
        {
            SettingsService.Register(Slider("f"));
            SettingsService.Set(P + "f", 0.25f);
            SettingsService.Unregister(P + "f");
            SettingsService.Register(Slider("f"));
            Assert.AreEqual(0.25f, SettingsService.Get(P + "f"));
        }

        [Test]
        public void Step_SnapsValue()
        {
            SettingDef def = Slider("g");
            def.Step = 0.25f;
            SettingsService.Register(def);
            SettingsService.Set(P + "g", 0.6f);
            Assert.AreEqual(0.5f, SettingsService.Get(P + "g"), 0.0001f);
        }

        [Test]
        public void Choice_UsesProviderAndClamps()
        {
            string id = P + "h";
            _ids.Add(id);
            SettingsService.Register(new SettingDef
            {
                Id = id, Category = "TestCat", Type = SettingType.Choice, Default = 0,
                Options = new[] { "ignored" }, OptionsProvider = () => new[] { "x", "y", "z" },
            });
            SettingsService.Set(id, 7f);
            Assert.AreEqual(2f, SettingsService.Get(id));
            Assert.AreEqual(3, SettingsService.All.Find(id).GetOptions().Length);
        }

        [Test]
        public void Toggle_Normalizes()
        {
            string id = P + "i";
            _ids.Add(id);
            SettingsService.Register(new SettingDef { Id = id, Category = "TestCat", Type = SettingType.Toggle });
            SettingsService.Set(id, 0.7f);
            Assert.AreEqual(1f, SettingsService.Get(id));
        }

        [Test]
        public void InCategory_IsOrdered()
        {
            SettingDef late = Slider("j"); late.Order = 5;
            SettingDef early = Slider("k"); early.Order = 1;
            SettingsService.Register(late);
            SettingsService.Register(early);
            var ids = new List<string>();
            foreach (SettingDef d in SettingsService.InCategory("TestCat")) ids.Add(d.Id);
            Assert.Less(ids.IndexOf(P + "k"), ids.IndexOf(P + "j"));
        }
    }

    internal static class ListExt
    {
        public static SettingDef Find(this IReadOnlyList<SettingDef> list, string id)
        {
            foreach (SettingDef d in list) if (d.Id == id) return d;
            return null;
        }
    }
}
