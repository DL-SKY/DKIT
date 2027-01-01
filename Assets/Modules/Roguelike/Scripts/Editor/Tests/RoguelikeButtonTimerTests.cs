using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Windows.Scripts.Components;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// The countdown under important buttons, with the real windows.
    /// </summary>
    public sealed class RoguelikeButtonTimerTests
    {
        private Func<float> _oldClock;
        private float _time;

        [SetUp]
        public void SetUp()
        {
            _oldClock = ButtonTimer.Now;
            ButtonTimer.Now = () => _time;
            _time = 100f;
        }

        [TearDown]
        public void TearDown()
        {
            ButtonTimer.Now = _oldClock;
        }

        [Test]
        public void EverySecondIsShownAndTheLastOneIsOne()
        {
            ButtonTimer timer = new ButtonTimer(3000);
            Assert.IsFalse(timer.IsRunning);

            timer.Start();
            Assert.AreEqual(3, timer.SecondsLeft);
            _time += 2.9f;
            Assert.AreEqual(1, timer.SecondsLeft);
            Assert.IsTrue(timer.IsRunning);
            _time += 0.1f;
            Assert.IsFalse(timer.IsRunning);

            timer.Start();
            timer.Stop();
            Assert.IsFalse(timer.IsRunning);
        }

        [Test]
        public void ZeroTimeTurnsTheTimerOff()
        {
            ButtonTimer timer = new ButtonTimer(0);
            timer.Start();
            Assert.IsFalse(timer.IsRunning);
        }

        [Test]
        public void LongPressTakesItsTimeFromTheRules()
        {
            float oldSeconds = PressButton.LongPressSeconds;
            try
            {
                PressButton.LongPressSeconds = 0f;
                RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
                new RoguelikeDefinitionsInitTask(1, definitions).Run();
                Assert.Greater(definitions.Rules.LongPressMs, 0);
                Assert.AreEqual(definitions.Rules.LongPressMs / 1000f, PressButton.LongPressSeconds);
            }
            finally
            {
                PressButton.LongPressSeconds = oldSeconds;
            }
        }

        [Test]
        public void WrongTimesInTheRulesAreReported()
        {
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            RoguelikeRulesDef rules = definitions.Rules;
            rules.ButtonTimerMs = 0;
            Assert.IsTrue(rules.IsUsable());

            rules.ButtonTimerMs = -1;
            CheckIssue("ButtonTimerMs");

            rules.ButtonTimerMs = 3000;
            rules.LongPressMs = 0;
            CheckIssue("LongPressMs");

            void CheckIssue(string field)
            {
                List<string> issues = new List<string>();
                RoguelikeDefinitionsValidation.CheckRules(rules, issues);
                Assert.IsFalse(rules.IsUsable());
                StringAssert.Contains(field, issues.Single());
            }
        }

        [Test]
        public void RoundingOfTheClockDoesNotAddASecond()
        {
            ButtonTimer timer = new ButtonTimer(3000);
            for (_time = 62f; _time < 64f; _time += 0.0137f)
            {
                timer.Start();
                Assert.AreEqual(3, timer.SecondsLeft);
            }
        }

        [TestCase("MainMenuView", 1)]
        [TestCase("RoguelikeConfirmView", 1)]
        public void ButtonsWaitForTheEndOfTheTimer(string prefab, int buttonCount)
        {
            GameObject window = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Prefabs/Views/Roguelike/" + prefab));
            try
            {
                ButtonTimerView view = window.GetComponentInChildren<ButtonTimerView>(true);
                SerializedObject data = new SerializedObject(view);
                TMP_Text text = (TMP_Text)data.FindProperty("_text").objectReferenceValue;
                SerializedProperty buttons = data.FindProperty("_buttons");
                Assert.AreEqual(buttonCount, buttons.arraySize);

                ButtonTimer timer = new ButtonTimer(3000);
                timer.Start();
                view.Init(timer);
                view.SetAllowed(true);
                Check("3", false);

                _time += 1.5f;
                Tick();
                Check("2", false);

                _time += 1.5f;
                Tick();
                Check(string.Empty, true);

                view.SetAllowed(false);
                Check(string.Empty, false);

                void Check(string seconds, bool isInteractable)
                {
                    Assert.AreEqual(seconds, text.text);
                    for (int i = 0; i < buttonCount; i++)
                        Assert.AreEqual(isInteractable, ((Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue).interactable);
                }

                // Unity does not call it outside of Play.
                void Tick()
                {
                    typeof(ButtonTimerView).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
            }
        }
    }
}
