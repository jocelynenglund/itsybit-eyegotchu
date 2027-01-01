using EyeGotchu;
using Xunit;

public class MacTests
{
    // Written after what ioreg prints; not copied from a real Mac yet.
    const string Users = "+-o Root  <class IORegistryEntry>\n    \"IOConsoleUsers\" = ({\"kCGSSessionOnConsoleKey\"=Yes,LOCKED\"kCGSSessionUserNameKey\"=\"ada\"})\n";
    [Fact] public void A_locked_mac() => Assert.True(Desk.LockedMac(Users.Replace("LOCKED", "\"CGSSessionScreenIsLocked\"=Yes,")));
    [Fact] public void A_mac_someone_is_using() => Assert.False(Desk.LockedMac(Users.Replace("LOCKED", "")));
    [Fact] public void No_answer_counts_as_not_locked() => Assert.False(Desk.LockedMac(""));
    [Fact] public void Starting_at_login_names_the_program() => Assert.Contains("<string>/Applications/A &amp; B.app/x</string>", Autostart.LaunchAgent("/Applications/A & B.app/x"));
}
