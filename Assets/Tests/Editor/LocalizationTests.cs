using System;
using Localization;
using NUnit.Framework;

public class LocalizationTests
{
    [Test]
    public void EveryKeyHasAllThreeLanguages()
    {
        foreach (var key in Loc.Keys)
        foreach (Language language in Enum.GetValues(typeof(Language)))
        {
            var text = Loc.Get(key, language);
            Assert.IsFalse(string.IsNullOrWhiteSpace(text), $"{key} / {language} is empty");
            Assert.AreNotEqual(key, text, $"{key} / {language} is missing");
        }
    }

    [Test]
    public void UnknownKeyIsShownAsIs()
    {
        Assert.AreEqual("II", Loc.Get("II"));
    }

    [Test]
    public void KazakhTextsUseKazakhLetters()
    {
        // Хотя бы в части переводов есть особые казахские буквы — значит, это не русский текст по ошибке
        int withKazakhLetters = 0;
        foreach (var key in Loc.Keys)
            if (Loc.Get(key, Language.Kazakh).IndexOfAny("ӘәҒғҚқҢңӨөҰұҮүҺһІі".ToCharArray()) >= 0) withKazakhLetters++;
        Assert.Greater(withKazakhLetters, 10);
    }
}
