using System.Linq;
using NOPings.Core;
using Xunit;

public class BindingTests
{
    // Stand-in for UnityEngine.KeyCode's names.
    private static readonly string[] Keys = { "P", "F5", "Space", "Delete" };
    private static bool IsKey(string name) => Keys.Contains(name);

    [Fact]
    public void AltSelect_IsAGameActionWithAlt()
    {
        Binding b = Binding.Parse("Alt+Select", IsKey);
        Assert.Equal(TriggerKind.GameAction, b.Kind);
        Assert.Equal("Select", b.Trigger);
        Assert.Equal(Modifiers.Alt, b.Modifiers);
    }

    [Fact]
    public void AKeyName_IsAKey() => Assert.Equal(TriggerKind.Key, Binding.Parse("Ctrl+P", IsKey).Kind);

    [Fact]
    public void MouseButtons_AreMouse()
    {
        Binding b = Binding.Parse("alt+shift+mouse2", IsKey);
        Assert.Equal(TriggerKind.Mouse, b.Kind);
        Assert.Equal(2, b.MouseButton);
        Assert.Equal(Modifiers.Alt | Modifiers.Shift, b.Modifiers);
    }

    [Fact]
    public void GameActionsMayHaveSpaces() => Assert.Equal("Deselect All", Binding.Parse("Alt + Deselect All", IsKey).Trigger);

    [Fact]
    public void NoModifier_IsAllowed() => Assert.Equal(Modifiers.None, Binding.Parse("F5", IsKey).Modifiers);

    [Theory]
    [InlineData("")]
    [InlineData("Alt+")]
    [InlineData("Alt")]
    [InlineData("Meta+Select")]
    [InlineData("Alt++Select")]
    [InlineData("Alt+Cancel:long")]
    [InlineData("Alt+Cancel:")]
    public void Malformed_IsNull(string text) => Assert.Null(Binding.Parse(text, IsKey));

    [Fact]
    public void ModifiersMustMatchExactly()
    {
        Binding b = Binding.Parse("Alt+Select", IsKey);
        Assert.True(b.ModifiersMatch(Modifiers.Alt));
        Assert.False(b.ModifiersMatch(Modifiers.Alt | Modifiers.Ctrl));
        Assert.False(b.ModifiersMatch(Modifiers.None));
    }

    [Fact]
    public void ToString_RoundTrips() => Assert.Equal("Alt+Ctrl+Mouse1", Binding.Parse("ctrl+alt+Mouse1", IsKey).ToString());

    [Fact]
    public void Hold_IsASuffix()
    {
        Binding b = Binding.Parse("Alt+Cancel:hold", IsKey);
        Assert.True(b.Hold);
        Assert.Equal("Cancel", b.Trigger);
        Assert.Equal(TriggerKind.GameAction, b.Kind);
        Assert.False(Binding.Parse("Alt+Cancel", IsKey).Hold);
        Assert.Equal("Alt+Cancel:hold", b.ToString());
    }
}
