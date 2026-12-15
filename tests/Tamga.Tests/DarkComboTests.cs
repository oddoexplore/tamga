using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Tamga;
using Xunit;

public class DarkComboTests
{
    [Fact]
    public void SecilinceAcilirListeHataVermez()
    {
        Exception? err = null; string? text = null;
        var t = new Thread(() =>
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => err = e.Exception;
            var f = new Form { Width = 500, Height = 300 };
            var c = new DarkCombo { Location = new Point(10, 10), Width = 300 };
            c.Items.Add("AX"); c.Items.Add("BY"); c.Text = "AX";
            f.Controls.Add(c); f.Show(); Application.DoEvents();
            for (var round = 0; round < 3; round++)
            {
                typeof(DarkCombo).GetMethod("Toggle", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(c, null);
                Application.DoEvents();
                var drop = (ToolStripDropDown)typeof(DarkCombo).GetField("_drop", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(c)!;
                var list = (DarkList)((Panel)((ToolStripControlHost)drop.Items[0]).Control).Controls[0];
                typeof(DarkList).GetMethod("OnMouseDown", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(list, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 20, 34 + 10, 0) });
                for (var i = 0; i < 20; i++) { Thread.Sleep(20); Application.DoEvents(); }
                c.Invalidate(); c.Update();
                Thread.Sleep(300); // yeniden açma korumasını geç
            }
            text = c.Text;
            f.Close();
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        Assert.Null(err);
        Assert.Equal("BY", text);
    }
}

