using EmberWick.Roguelite.Core;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.Core
{
    public class InputGlyphLogicTests
    {
        [TestCase("DualSenseGamepadHID", "DualSense Wireless Controller", null, GamepadGlyphStyle.PlayStation)]
        [TestCase("DualShock4GamepadHID", null, null, GamepadGlyphStyle.PlayStation)]
        [TestCase("SwitchProControllerHID", "Nintendo Switch Pro Controller", null, GamepadGlyphStyle.Nintendo)]
        [TestCase("XInputControllerWindows", "Xbox Controller", null, GamepadGlyphStyle.Xbox)]
        [TestCase("GenericGamepad", "USB Gamepad", null, GamepadGlyphStyle.Xbox)]
        public void DetectStyle_ClassifiesControllerFamilies(string name, string display, string layout, GamepadGlyphStyle expected)
        {
            Assert.AreEqual(expected, InputGlyphLogic.DetectStyle(name, display, layout));
        }

        [Test]
        public void FormatControlPath_MapsFaceAndShoulderButtonsPerFamily()
        {
            Assert.AreEqual("A", InputGlyphLogic.FormatControlPath("<Gamepad>/buttonSouth", GamepadGlyphStyle.Xbox));
            Assert.AreEqual("Y", InputGlyphLogic.FormatControlPath("<Gamepad>/buttonNorth", GamepadGlyphStyle.Xbox));
            Assert.AreEqual("RT", InputGlyphLogic.FormatControlPath("<Gamepad>/rightTrigger", GamepadGlyphStyle.Xbox));

            Assert.AreEqual("X", InputGlyphLogic.FormatControlPath("<Gamepad>/buttonSouth", GamepadGlyphStyle.PlayStation));
            Assert.AreEqual("O", InputGlyphLogic.FormatControlPath("<Gamepad>/buttonEast", GamepadGlyphStyle.PlayStation));
            Assert.AreEqual("Üçgen", InputGlyphLogic.FormatControlPath("<Gamepad>/buttonNorth", GamepadGlyphStyle.PlayStation, Language.Turkish));
            Assert.AreEqual("Tri", InputGlyphLogic.FormatControlPath("<Gamepad>/buttonNorth", GamepadGlyphStyle.PlayStation, Language.English));
            Assert.AreEqual("R2", InputGlyphLogic.FormatControlPath("<Gamepad>/rightTrigger", GamepadGlyphStyle.PlayStation));

            Assert.AreEqual("E", InputGlyphLogic.FormatControlPath("<Keyboard>/e", GamepadGlyphStyle.Xbox));
            Assert.AreEqual("Esc", InputGlyphLogic.FormatControlPath("<Keyboard>/escape", GamepadGlyphStyle.Xbox));
            Assert.AreEqual("LMB", InputGlyphLogic.FormatControlPath("<Mouse>/leftButton", GamepadGlyphStyle.Xbox));
        }

        [Test]
        public void FormatInteractPrompt_ReplacesBracketTagOrPrepends()
        {
            Assert.AreEqual("[Y] Güç Sunağı", InputGlyphLogic.FormatInteractPrompt("[E] Güç Sunağı", "Y"));
            Assert.AreEqual("[Üçgen] Zindana İn", InputGlyphLogic.FormatInteractPrompt("[E] Zindana İn", "Üçgen"));
            Assert.AreEqual("[Y] Konuş", InputGlyphLogic.FormatInteractPrompt("Konuş", "Y"));
            Assert.AreEqual("[E] Al", InputGlyphLogic.FormatInteractPrompt("[E] Al", string.Empty));
        }

        [Test]
        public void FormatSkipHint_ReplacesTrailingBracketTag()
        {
            Assert.AreEqual("Atla [B]", InputGlyphLogic.FormatSkipHint("Atla [Esc]", "B"));
            Assert.AreEqual("Skip [O]", InputGlyphLogic.FormatSkipHint("Skip [Esc]", "O"));
            Assert.AreEqual("Atla [B]", InputGlyphLogic.FormatSkipHint("Atla", "B"));
        }
    }
}
