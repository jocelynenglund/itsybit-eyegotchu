using EyeGotchu;
using Xunit;

public class OneWindowTests
{
    [Fact]
    public void A_second_one_sees_that_the_first_is_open_until_it_closes()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        var folder = Path.Combine(root, "data");
        try
        {
            Assert.False(OneWindow.IsOpen(folder)); Assert.False(Directory.Exists(folder));   // asking leaves nothing behind
            using (var first = OneWindow.Open(folder))
            {
                Assert.NotNull(first);
                Assert.True(OneWindow.IsOpen(folder)); Assert.Null(OneWindow.Open(folder));
            }
            Assert.False(OneWindow.IsOpen(folder));
            using var next = OneWindow.Open(folder); Assert.NotNull(next);
        }
        finally { Directory.Delete(root, true); }
    }
}
