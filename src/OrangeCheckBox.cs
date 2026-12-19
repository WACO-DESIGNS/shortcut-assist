using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

public class OrangeCheckBox : CheckBox
{
	public Color AccentColor = UiPalette.Orange;

	public OrangeCheckBox()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Cursor = Cursors.Hand;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		e.Graphics.Clear(BackColor);
		int num = (base.Height - 15) / 2;
		Rectangle rect = new Rectangle(1, num, 15, 15);
		using (SolidBrush brush = new SolidBrush(base.Checked ? AccentColor : Color.FromArgb(105, 111, 120)))
		{
			e.Graphics.FillRectangle(brush, rect);
		}
		if (base.Checked)
		{
			using Pen pen = new Pen(Color.FromArgb(25, 25, 25), 2f);
			e.Graphics.DrawLines(pen, new Point[3]
			{
				new Point(4, num + 7),
				new Point(7, num + 10),
				new Point(13, num + 4)
			});
		}
		using SolidBrush brush2 = new SolidBrush(ForeColor);
		e.Graphics.DrawString(Text, Font, brush2, new RectangleF(24f, 0f, base.Width - 25, base.Height), new StringFormat
		{
			LineAlignment = StringAlignment.Center,
			Trimming = StringTrimming.EllipsisCharacter
		});
	}
}
