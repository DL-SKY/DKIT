using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Windows about races and classes.
    /// </summary>
    public sealed class RoguelikeOriginTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeLocalization _localization;
        private RoguelikeOriginDescriber _describer;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            _describer = new RoguelikeOriginDescriber(_definitions, new RoguelikeItemDescriber(_definitions, _localization), _localization);
        }

        [Test]
        public void ClassTellsWhatItHasAndWhatItMayGet()
        {
            RoguelikeOriginInfo info = _describer.DescribeClass("Warrior");
            Assert.AreEqual("Воин", info.Name);
            StringAssert.Contains("Умения: Оглушающий удар", info.Text);
            StringAssert.Contains("На 5 уровне: Круговой удар", info.Text);
            StringAssert.Contains("Способности класса на выбор: Ветеран", info.Text);
            StringAssert.Contains("Толстая кожа", info.Text);
            CollectionAssert.IsSubsetOf(
                new[] { "Skill.StunningBlow", "Skill.Whirlwind", "Perk.Veteran", "Perk.ThickSkin" }, info.Signs.Select(sign => sign.Id));

            // Perks of races and of other classes are never offered.
            CollectionAssert.DoesNotContain(info.Signs.Select(sign => sign.Id), "Perk.DwarfBlood");
            CollectionAssert.DoesNotContain(info.Signs.Select(sign => sign.Id), "Perk.Thrift");
        }

        [Test]
        public void RaceTellsItsPerksAndSkills()
        {
            RoguelikeOriginInfo info = _describer.DescribeRace("Dragonborn");
            Assert.AreEqual("Драконорождённый", info.Name);
            StringAssert.Contains("Кровь дракона", info.Text);
            CollectionAssert.AreEqual(new[] { "Skill.DragonBreath", "Perk.DragonBlood" }, info.Signs.Select(sign => sign.Id));
        }

        [Test]
        public void RaceWithoutPerksSaysSo()
        {
            RoguelikeOriginInfo info = _describer.DescribeRace("Human");
            Assert.AreEqual(_localization.Get(RoguelikeTextKeys.ORIGIN_RACE_PLAIN), info.Text);
            Assert.IsEmpty(info.Signs);
        }

        [Test]
        public void LostRaceOrClassHasNothingToTell()
        {
            Assert.IsNull(_describer.DescribeRace(null));
            Assert.IsNull(_describer.DescribeRace("Nope"));
            Assert.IsNull(_describer.DescribeClass(null));
            Assert.IsNull(_describer.DescribeClass("Nope"));
        }

        [Test]
        public void EveryRaceAndClassIsExplainedInEveryLanguage([Values(SystemLanguage.Russian, SystemLanguage.English)] SystemLanguage language)
        {
            Assert.IsTrue(_localization.TrySelect(language));
            foreach (RoguelikeOriginInfo info in _definitions.Races.Keys.Select(_describer.DescribeRace)
                .Concat(_definitions.Classes.Keys.Select(_describer.DescribeClass)))
            {
                Assert.IsNotEmpty(info.Name);
                Assert.IsNotEmpty(info.Text);
                CollectionAssert.AllItemsAreUnique(info.Signs.Select(sign => sign.Id));
                foreach (string text in info.Signs.SelectMany(sign => new[] { sign.Name, sign.Text }).Append(info.Name).Append(info.Text))
                {
                    // A lost text is shown as its key.
                    StringAssert.DoesNotMatch(@"[a-z_]+\.[a-z_]+", text);
                    StringAssert.DoesNotContain("{", text);
                }

                foreach (string sprite in info.Signs.Select(sign => sign.Sprite))
                    Assert.IsNotNull(Resources.Load<Sprite>(sprite), sprite);
            }
        }
    }
}
