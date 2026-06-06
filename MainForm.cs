using System;
using System.Drawing;
using System.Windows.Forms;
using Gigasoft.ProEssentials;
using Gigasoft.ProEssentials.Enums;

namespace LogLogDragMeasure
{
    /// <summary>
    /// ProEssentials WinForms — Log-Log Axes &amp; Quick Annotation Drag Measure  (.NET 8)
    ///
    /// Code-built WinForms port. Log-log scatter chart with a left-drag
    /// measurement tool: while dragging, six quick annotations (CacheBmp2 overlay)
    /// form a measurement rectangle with X/Y delta labels — no full chart rebuild.
    ///
    /// PORT NOTES (only host pieces changed; the chart configuration, the
    /// quick-annotation logic, and the ConvPixelToGraph math are IDENTICAL to the
    /// WPF code-behind):
    ///   - WPF MouseDown/MouseUp used MouseButtonEventArgs; WinForms uses
    ///     MouseEventArgs and we gate on e.Button == MouseButtons.Left.
    ///   - WPF MouseMove used MouseEventArgs (System.Windows.Input); WinForms uses
    ///     MouseEventArgs (System.Windows.Forms) — resolves automatically.
    ///   - LastMouseMove / GetRectGraph return System.Drawing.Point / Rectangle on
    ///     the WinForms build (WPF: System.Windows.Point / Rect). Rectangle.
    ///     Contains(Point) exists; coordinates are int (no casts needed).
    ///   - System.Windows.Media.Color -> System.Drawing.Color.
    /// </summary>
    public class MainForm : Form
    {
        private Pesgo Pesgo1;

        // ── Drag measurement state ────────────────────────────────────────
        bool   _dragging   = false;
        double _dragStartX = 0;
        double _dragStartY = 0;

        public MainForm()
        {
            Pesgo1 = new Pesgo();
            Pesgo1.Dock = DockStyle.Fill;
            Pesgo1.MouseDown += Pesgo1_MouseDown;
            Pesgo1.MouseMove += Pesgo1_MouseMove;
            Pesgo1.MouseUp   += Pesgo1_MouseUp;
            Controls.Add(Pesgo1);

            Text = "ProEssentials — Log-Log Axes & Quick Annotation Drag Measure";
            ClientSize = new Size(1100, 750);
            MinimumSize = new Size(700, 500);
            BackColor = Color.FromArgb(0x00, 0x1A, 0x20);
            StartPosition = FormStartPosition.CenterScreen;

            this.Load += MainForm_Load;
            this.FormClosing += MainForm_FormClosing;
        }

        // -----------------------------------------------------------------------
        // MainForm_Load — chart initialization (WinForms Form.Load)
        // BELOW: IDENTICAL to WPF except Media.Color → Drawing.Color.
        // -----------------------------------------------------------------------
        private void MainForm_Load(object sender, EventArgs e)
        {
            // Step 1 — Data: 2 subsets × 500 points spanning multiple decades
            Pesgo1.PeData.Subsets = 2;
            Pesgo1.PeData.Points  = 500;

            var rand = new Random(42);

            for (int s = 0; s <= 1; s++)
            {
                for (int p = 0; p <= 499; p++)
                {
                    Pesgo1.PeData.X[s, p] = (p + 1) * 1700f;
                    Pesgo1.PeData.Y[s, p] = (float)(
                        ((p + 1) * 100)
                        + ((rand.NextDouble() * 850) * (p + 1) * (s + 1)));
                }
            }

            // Step 2 — Log-Log axis scales
            Pesgo1.PeGrid.Configure.XAxisScaleControl = Gigasoft.ProEssentials.Enums.ScaleControl.Log;
            Pesgo1.PeGrid.Configure.YAxisScaleControl = Gigasoft.ProEssentials.Enums.ScaleControl.Log;

            // Step 3 — Plotting method and point appearance
            Pesgo1.PePlot.Method = SGraphPlottingMethod.Point;
            Pesgo1.PePlot.MarkDataPoints = false;

            Pesgo1.PeLegend.SubsetPointTypes[0] = PointType.DotSolid;
            Pesgo1.PeLegend.SubsetPointTypes[1] = PointType.DotSolid;

            Pesgo1.PeColor.SubsetColors[0] = Color.FromArgb(255,   0, 229, 229); // cyan
            Pesgo1.PeColor.SubsetColors[1] = Color.FromArgb(255, 255, 210,   0); // gold

            // Step 4 — Quick Annotation infrastructure (auto-managed on the control)

            // Step 5 — DataCross cursor
            Pesgo1.PeUserInterface.Cursor.Mode                          = CursorMode.DataCross;
            Pesgo1.PeUserInterface.Cursor.MouseCursorControl            = true;
            Pesgo1.PeUserInterface.Cursor.MouseCursorControlClosestPoint = false;
            Pesgo1.PeUserInterface.HotSpot.Data                         = true;

            Pesgo1.PeUserInterface.Cursor.CursorColor  = Color.FromArgb(255, 255, 48, 48); // red
            Pesgo1.PeUserInterface.Cursor.VertLineType = LineAnnotationType.Dash;
            Pesgo1.PeUserInterface.Cursor.HorzLineType = LineAnnotationType.Dash;

            Pesgo1.PeConfigure.CacheBmp2 = true; // Needed for colored cursor and quick annotations 
            Pesgo1.PeUserInterface.Cursor.DrawCursorToCache = true;


            Pesgo1.PeUserInterface.Cursor.PromptTracking = true;
            Pesgo1.PeUserInterface.Cursor.PromptLocation = CursorPromptLocation.ToolTip;
            Pesgo1.PeUserInterface.Cursor.PromptStyle    = CursorPromptStyle.XYValues;

            // Step 6 — Zoom configuration (left button reserved for drag-measure)
            Pesgo1.PeUserInterface.Allow.Zooming   = AllowZooming.None;
            Pesgo1.PeUserInterface.Allow.ZoomStyle = ZoomStyle.Ro2Not;

            Pesgo1.PeUserInterface.Scrollbar.ScrollingHorzZoom        = true;
            Pesgo1.PeUserInterface.Scrollbar.ScrollingVertZoom        = true;
            Pesgo1.PeUserInterface.Scrollbar.MouseWheelFunction       = MouseWheelFunction.HorizontalVerticalZoom;
            Pesgo1.PeUserInterface.Scrollbar.MouseWheelZoomSmoothness = 8;
            Pesgo1.PeUserInterface.Scrollbar.MouseDraggingX           = false;
            Pesgo1.PeUserInterface.Scrollbar.MouseDraggingY           = false;

            // Step 7 — Style
            Pesgo1.PeColor.BitmapGradientMode = true;
            Pesgo1.PeColor.QuickStyle         = QuickStyle.DarkNoBorder;
            Pesgo1.PeColor.GridBold           = true;

            Pesgo1.PeGrid.InFront     = true;
            Pesgo1.PeGrid.LineControl = GridLineControl.Both;
            Pesgo1.PeGrid.Style       = GridStyle.Dot;

            Pesgo1.PeFont.FontSize       = Gigasoft.ProEssentials.Enums.FontSize.Large;
            Pesgo1.PeFont.Fixed          = true;
            Pesgo1.PeFont.MainTitle.Bold = true;

            Pesgo1.PeConfigure.PrepareImages     = true;
            Pesgo1.PeConfigure.AntiAliasGraphics = true;
            Pesgo1.PeConfigure.ImageAdjustLeft   = 25;

            // Step 8 — Titles
            Pesgo1.PeString.MainTitle  = "Log-Log Axes — Intelligent Scale on Zoom";
            Pesgo1.PeString.SubTitle   = "Mouse wheel zooms both axes  ·  Left-drag draws measurement tool";
            Pesgo1.PeString.XAxisLabel = "Log X";
            Pesgo1.PeString.YAxisLabel = "Log Y";

            // Step 9 — ReinitializeResetImage
            Pesgo1.PeFunction.ReinitializeResetImage();
            Pesgo1.Invalidate();
        }

        // -----------------------------------------------------------------------
        // ConvPixelToGraphClamped — pixel → data coordinates, clamped.
        // PORT NOTE: pt is System.Drawing.Point (int X/Y) on WinForms; no casts.
        // ConvPixelToGraph signature/ref-parameter pattern is unchanged.
        // -----------------------------------------------------------------------
        void ConvPixelToGraphClamped(System.Drawing.Point pt,
                                     out double fX, out double fY)
        {
            int nA = 0;
            int nX = pt.X;
            int nY = pt.Y;
            fX = 0; fY = 0;

            Pesgo1.PeFunction.ConvPixelToGraph(ref nA, ref nX, ref nY,
                                                ref fX, ref fY,
                                                false, false, false);

            fX = Math.Max(Pesgo1.PeGrid.Configure.ManualMinX,
                 Math.Min(Pesgo1.PeGrid.Configure.ManualMaxX, fX));
            fY = Math.Max(Pesgo1.PeGrid.Configure.ManualMinY,
                 Math.Min(Pesgo1.PeGrid.Configure.ManualMaxY, fY));
        }

        // -----------------------------------------------------------------------
        // Pesgo1_MouseDown — capture drag start point.
        // PORT NOTE: WPF MouseButtonEventArgs -> WinForms MouseEventArgs; gate on
        // the left button explicitly.
        // -----------------------------------------------------------------------
        private void Pesgo1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            System.Drawing.Point     pt = Pesgo1.PeUserInterface.Cursor.LastMouseMove;
            System.Drawing.Rectangle r  = Pesgo1.PeFunction.GetRectGraph();

            if (!r.Contains(pt))
                return;

            _dragging = true;

            ConvPixelToGraphClamped(pt, out _dragStartX, out _dragStartY);

            Pesgo1.PeUserInterface.Cursor.PromptStyle = CursorPromptStyle.None;
        }

        // -----------------------------------------------------------------------
        // Pesgo1_MouseMove — rebuild and display the quick annotation overlay.
        // The annotation array logic is IDENTICAL to WPF; only the geometry types
        // (Drawing.Point/Rectangle) differ.
        // -----------------------------------------------------------------------
        private void Pesgo1_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;

            System.Drawing.Point     pt = Pesgo1.PeUserInterface.Cursor.LastMouseMove;
            System.Drawing.Rectangle r  = Pesgo1.PeFunction.GetRectGraph();

            if (!r.Contains(pt))
                return;

            ConvPixelToGraphClamped(pt, out double fX, out double fY);

            double dLeft   = Math.Min(_dragStartX, fX);
            double dRight  = Math.Max(_dragStartX, fX);
            double dTop    = Math.Max(_dragStartY, fY);
            double dBottom = Math.Min(_dragStartY, fY);

            // [0] TopLeft corner
            Pesgo1.PeAnnotation.Graph.X[0]    = dLeft;
            Pesgo1.PeAnnotation.Graph.Y[0]    = dTop;
            Pesgo1.PeAnnotation.Graph.Type[0] = ((int)GraphAnnotationType.TopLeft + 1) * -1;

            // [1] BottomRight corner
            Pesgo1.PeAnnotation.Graph.X[1]    = dRight;
            Pesgo1.PeAnnotation.Graph.Y[1]    = dBottom;
            Pesgo1.PeAnnotation.Graph.Type[1] = ((int)GraphAnnotationType.BottomRight + 1) * -1;

            // [2] Semi-transparent filled background
            Pesgo1.PeAnnotation.Graph.X[2]             = dRight;
            Pesgo1.PeAnnotation.Graph.Y[2]             = dBottom;
            Pesgo1.PeAnnotation.Graph.Type[2]          = ((int)GraphAnnotationType.RoundRectFill + 1) * -1;
            Pesgo1.PeAnnotation.Graph.Color[2]         = Color.FromArgb( 70, 198, 198, 198);
            Pesgo1.PeAnnotation.Graph.Text[2]          = "";
            Pesgo1.PeAnnotation.Graph.GradientStyle[2] = (int)PlotGradientStyle.RadialBottomRight;
            Pesgo1.PeAnnotation.Graph.GradientColor[2] = Color.FromArgb(170, 255, 255, 255);

            // [3] White border outline
            Pesgo1.PeAnnotation.Graph.X[3]     = dRight;
            Pesgo1.PeAnnotation.Graph.Y[3]     = dBottom;
            Pesgo1.PeAnnotation.Graph.Type[3]  = ((int)GraphAnnotationType.RoundRectMedium + 1) * -1;
            Pesgo1.PeAnnotation.Graph.Color[3] = Color.FromArgb(255, 255, 255, 255);
            Pesgo1.PeAnnotation.Graph.Text[3]  = "";

            // [4] X-delta label — geometric-mean centered (log axis)
            double centeredXLog = (Math.Log10(fX) + Math.Log10(_dragStartX)) / 2.0;
            double centeredX    = Math.Pow(10.0, centeredXLog);
            double deltaX       = Math.Abs(fX - _dragStartX);

            Pesgo1.PeAnnotation.Graph.X[4]     = centeredX;
            Pesgo1.PeAnnotation.Graph.Y[4]     = dTop;
            Pesgo1.PeAnnotation.Graph.Type[4]  = ((int)GraphAnnotationType.NoSymbol + 1) * -1;
            Pesgo1.PeAnnotation.Graph.Color[4] = Color.FromArgb(255, 0, 255, 0);
            Pesgo1.PeAnnotation.Graph.Text[4]  = $"|c<~ {deltaX:0.#} ~>";

            // [5] Y-delta label — geometric-mean centered (log axis)
            double centeredYLog = (Math.Log10(fY) + Math.Log10(_dragStartY)) / 2.0;
            double centeredY    = Math.Pow(10.0, centeredYLog);
            double deltaY       = Math.Abs(fY - _dragStartY);

            Pesgo1.PeAnnotation.Graph.X[5]     = dRight;
            Pesgo1.PeAnnotation.Graph.Y[5]     = centeredY;
            Pesgo1.PeAnnotation.Graph.Type[5]  = ((int)GraphAnnotationType.NoSymbol + 1) * -1;
            Pesgo1.PeAnnotation.Graph.Color[5] = Color.FromArgb(255, 0, 255, 0);
            Pesgo1.PeAnnotation.Graph.Text[5]  = $"|D<~ {deltaY:0.#} ~>";

            Pesgo1.PeAnnotation.Graph.TextSize = 120;

            Pesgo1.PeAnnotation.Graph.Show = true;
            Pesgo1.PeAnnotation.Show       = true;

            Pesgo1.PeAnnotation.ShowingQuickAnnotations = true;
            Pesgo1.Invalidate();
            Pesgo1.Refresh();
        }

        // -----------------------------------------------------------------------
        // Pesgo1_MouseUp — clear the quick annotation overlay.
        // PORT NOTE: WPF MouseButtonEventArgs -> WinForms MouseEventArgs; gate on
        // the left button.
        // -----------------------------------------------------------------------
        private void Pesgo1_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            if (!_dragging)
                return;

            _dragging = false;

            Pesgo1.PeAnnotation.ShowingQuickAnnotations = false;
            Pesgo1.PeAnnotation.HidingQuickAnnotations  = true;

            Pesgo1.PeUserInterface.Cursor.PromptStyle = CursorPromptStyle.XYValues;

            Pesgo1.Invalidate();
            Pesgo1.Refresh();
        }

        // WPF Window.Closing -> WinForms FormClosing
        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
        }
    }
}
