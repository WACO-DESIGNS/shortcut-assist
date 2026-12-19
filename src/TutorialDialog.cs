using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FusionAssist;

internal sealed class TutorialDialog : Form
{
	private static readonly Color Cutout = Color.Magenta;

	private readonly IList<TutorialStep> steps;

	private readonly Panel card;

	private readonly Label progress;

	private readonly Label heading;

	private readonly Label body;

	private readonly Panel hudPreview;

	private readonly WheelButton back;

	private readonly WheelButton next;

	private readonly WheelButton skip;

	private Rectangle highlight;

	private int index;

	internal TutorialDialog(Form owner, IList<TutorialStep> steps)
	{
		TutorialDialog tutorialDialog = this;
		this.steps = steps;
		Text = "Shortcut Assist tutorial";
		base.FormBorderStyle = FormBorderStyle.None;
		base.StartPosition = FormStartPosition.Manual;
		base.ShowInTaskbar = false;
		BackColor = (base.TransparencyKey = Cutout);
		DoubleBuffered = true;
		Rectangle rectangle = owner.RectangleToScreen(owner.ClientRectangle);
		Rectangle rectangle2 = Rectangle.Intersect(rectangle, Screen.FromControl(owner).WorkingArea);
		base.Bounds = (rectangle2.IsEmpty ? rectangle : rectangle2);
		card = new TutorialCard();
		progress = new Label
		{
			Font = new Font("Segoe UI", 9f, FontStyle.Bold),
			ForeColor = WheelVisual.AccentText(UiPalette.Orange)
		};
		heading = new Label
		{
			Font = new Font("Segoe UI", 13f, FontStyle.Bold),
			ForeColor = WheelVisual.Ink
		};
		body = new Label
		{
			Font = new Font("Segoe UI", 10f),
			ForeColor = WheelVisual.Ink,
			UseMnemonic = false
		};
		hudPreview = new Panel
		{
			AccessibleName = "Mini HUD preview showing Fusion 360"
		};
		hudPreview.Paint += delegate(object s, PaintEventArgs e)
		{
			MiniHud.DrawPreview(e.Graphics, tutorialDialog.hudPreview.ClientSize, UiPalette.For(WheelVisual.Light ? "Light" : "Dark", "fusion"), active: true, focused: true, "Fusion 360");
		};
		back = new WheelButton("Back");
		next = new WheelButton("Next")
		{
			SelectedAccent = true
		};
		skip = new WheelButton("Skip tutorial")
		{
			DialogResult = DialogResult.Cancel
		};
		back.Click += delegate
		{
			tutorialDialog.ShowStep(tutorialDialog.index - 1);
		};
		next.Click += delegate
		{
			if (index + 1 == steps.Count)
			{
				DialogResult = DialogResult.OK;
			}
			else
			{
				ShowStep(index + 1);
			}
		};
		card.Controls.AddRange(new Control[7] { progress, heading, body, hudPreview, skip, back, next });
		base.Controls.Add(card);
		base.AcceptButton = next;
		base.CancelButton = skip;
		base.Shown += delegate
		{
			tutorialDialog.next.Select();
		};
		ShowStep(0);
	}

	private void ShowStep(int stepIndex)
	{
		index = stepIndex;
		TutorialStep tutorialStep = steps[index];
		Rectangle b = RectangleToClient(tutorialStep.Target);
		b.Inflate(4, 4);
		highlight = Rectangle.Intersect(Rectangle.Inflate(base.ClientRectangle, -3, -3), b);
		progress.Text = index + 1 + " of " + steps.Count;
		heading.Text = tutorialStep.Title;
		body.Text = tutorialStep.Description;
		back.Enabled = index > 0;
		next.Text = ((index + 1 == steps.Count) ? "Done" : "Next");
		int width = 268;
		int num = Math.Max(18, progress.PreferredHeight);
		int num2 = Math.Max(26, heading.PreferredHeight);
		int num3 = body.GetPreferredSize(new Size(width, 0)).Height + 4;
		int num4 = 13 + num + 3;
		int num5 = num4 + num2 + 5;
		int num6 = num5 + num3 + 12;
		int num7 = (tutorialStep.ShowsMiniHud ? (num6 + 40) : (num5 + num3)) + 18;
		card.SuspendLayout();
		card.Bounds = PlaceCard(new Size(300, num7 + 46));
		progress.SetBounds(16, 13, width, num);
		heading.SetBounds(16, num4, width, num2);
		body.SetBounds(16, num5, width, num3);
		hudPreview.Visible = tutorialStep.ShowsMiniHud;
		hudPreview.SetBounds(16, num6, width, 40);
		skip.SetBounds(16, num7, 110, 30);
		back.SetBounds(138, num7, 68, 30);
		next.SetBounds(214, num7, 70, 30);
		card.ResumeLayout(performLayout: false);
		Invalidate(invalidateChildren: true);
	}

	private Rectangle PlaceCard(Size size)
	{
		Rectangle rectangle = Rectangle.Inflate(base.ClientRectangle, -12, -12);
		int x = Math.Max(rectangle.Left, Math.Min(highlight.Left, rectangle.Right - size.Width));
		int y = Math.Max(rectangle.Top, Math.Min(highlight.Top, rectangle.Bottom - size.Height));
		Rectangle[] array = new Rectangle[4]
		{
			new Rectangle(x, highlight.Bottom + 14, size.Width, size.Height),
			new Rectangle(x, highlight.Top - 14 - size.Height, size.Width, size.Height),
			new Rectangle(highlight.Right + 14, y, size.Width, size.Height),
			new Rectangle(highlight.Left - 14 - size.Width, y, size.Width, size.Height)
		};
		foreach (Rectangle rectangle2 in array)
		{
			if (rectangle.Contains(rectangle2))
			{
				return rectangle2;
			}
		}
		return new Rectangle(x, rectangle.Bottom - size.Height, size.Width, size.Height);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (highlight.Width <= 0 || highlight.Height <= 0)
		{
			return;
		}
		using (Pen pen = new Pen(UiPalette.Orange, 3f))
		{
			e.Graphics.DrawRectangle(pen, highlight);
		}
		Rectangle bounds = card.Bounds;
		int num = Math.Max(bounds.Left + 16, Math.Min(highlight.Left + highlight.Width / 2, bounds.Right - 16));
		int num2 = Math.Max(bounds.Top + 16, Math.Min(highlight.Top + highlight.Height / 2, bounds.Bottom - 16));
		Point[] points;
		if (bounds.Top > highlight.Bottom)
		{
			points = new Point[3]
			{
				new Point(num - 7, bounds.Top),
				new Point(num, bounds.Top - 8),
				new Point(num + 7, bounds.Top)
			};
		}
		else if (bounds.Bottom < highlight.Top)
		{
			points = new Point[3]
			{
				new Point(num - 7, bounds.Bottom - 1),
				new Point(num, bounds.Bottom + 7),
				new Point(num + 7, bounds.Bottom - 1)
			};
		}
		else if (bounds.Left > highlight.Right)
		{
			points = new Point[3]
			{
				new Point(bounds.Left, num2 - 7),
				new Point(bounds.Left - 8, num2),
				new Point(bounds.Left, num2 + 7)
			};
		}
		else
		{
			if (bounds.Right >= highlight.Left)
			{
				return;
			}
			points = new Point[3]
			{
				new Point(bounds.Right - 1, num2 - 7),
				new Point(bounds.Right + 7, num2),
				new Point(bounds.Right - 1, num2 + 7)
			};
		}
		using SolidBrush brush = new SolidBrush(UiPalette.Orange);
		e.Graphics.FillPolygon(brush, points);
	}
}
