using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElevatorSimulator.Helpers
{
    /// <summary>
    /// Helper class to create images and icons for the elevator simulator
    /// </summary>
    public static class ImageHelper
    {
        /// <summary>
        /// Create an open door icon
        /// </summary>
        public static Bitmap CreateOpenDoorIcon(int width, int height)
        {
            var bitmap = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Draw left door (open position)
                var leftDoorBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, width / 4, height),
                    Color.Silver,
                    Color.Gray,
                    LinearGradientMode.Horizontal);
                g.FillRectangle(leftDoorBrush, 0, 0, width / 4, height);

                // Draw right door (open position)
                var rightDoorBrush = new LinearGradientBrush(
                    new Rectangle(width * 3 / 4, 0, width / 4, height),
                    Color.Gray,
                    Color.Silver,
                    LinearGradientMode.Horizontal);
                g.FillRectangle(rightDoorBrush, width * 3 / 4, 0, width / 4, height);

                // Draw arrows showing opening direction
                using (var pen = new Pen(Color.DarkGreen, 3))
                {
                    pen.EndCap = LineCap.ArrowAnchor;
                    // Left arrow
                    g.DrawLine(pen, width / 2 - 5, height / 2, width / 4 + 5, height / 2);
                    // Right arrow
                    g.DrawLine(pen, width / 2 + 5, height / 2, width * 3 / 4 - 5, height / 2);
                }
            }
            return bitmap;
        }

        /// <summary>
        /// Create a close door icon
        /// </summary>
        public static Bitmap CreateCloseDoorIcon(int width, int height)
        {
            var bitmap = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Draw left door (closed position)
                var leftDoorBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, width / 2, height),
                    Color.Silver,
                    Color.Gray,
                    LinearGradientMode.Horizontal);
                g.FillRectangle(leftDoorBrush, width / 4, 0, width / 4, height);

                // Draw right door (closed position)
                var rightDoorBrush = new LinearGradientBrush(
                    new Rectangle(width / 2, 0, width / 2, height),
                    Color.Gray,
                    Color.Silver,
                    LinearGradientMode.Horizontal);
                g.FillRectangle(rightDoorBrush, width / 2, 0, width / 4, height);

                // Draw arrows showing closing direction
                using (var pen = new Pen(Color.DarkRed, 3))
                {
                    pen.EndCap = LineCap.ArrowAnchor;
                    // Right arrow
                    g.DrawLine(pen, width / 4 + 5, height / 2, width / 2 - 5, height / 2);
                    // Left arrow
                    g.DrawLine(pen, width * 3 / 4 - 5, height / 2, width / 2 + 5, height / 2);
                }
            }
            return bitmap;
        }

        /// <summary>
        /// Create elevator floor indicator icon
        /// </summary>
        public static Bitmap CreateFloorIndicator(int width, int height, bool isActive)
        {
            var bitmap = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                var color = isActive ? Color.LimeGreen : Color.DarkGray;
                var brush = new SolidBrush(color);

                // Draw filled circle for active floor
                var margin = 5;
                g.FillEllipse(brush, margin, margin, width - margin * 2, height - margin * 2);

                if (isActive)
                {
                    // Add glow effect
                    using (var glowBrush = new SolidBrush(Color.FromArgb(100, Color.Yellow)))
                    {
                        g.FillEllipse(glowBrush, margin - 2, margin - 2,
                            width - margin * 2 + 4, height - margin * 2 + 4);
                    }
                }
            }
            return bitmap;
        }

        /// <summary>
        /// Create a textured elevator door panel
        /// </summary>
        public static Bitmap CreateDoorTexture(int width, int height, bool isLeft)
        {
            var bitmap = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;

                // Gradient from light to dark
                var brush = new LinearGradientBrush(
                    new Rectangle(0, 0, width, height),
                    Color.Silver,
                    Color.DarkGray,
                    isLeft ? LinearGradientMode.Horizontal : LinearGradientMode.Horizontal);

                g.FillRectangle(brush, 0, 0, width, height);

                // Add vertical lines for texture
                using (var pen = new Pen(Color.FromArgb(50, Color.White), 2))
                {
                    for (int x = 10; x < width; x += 15)
                    {
                        g.DrawLine(pen, x, 0, x, height);
                    }
                }

                // Add handle
                var handleWidth = 8;
                var handleHeight = 40;
                var handleX = isLeft ? width - handleWidth - 5 : 5;
                var handleY = height / 2 - handleHeight / 2;

                using (var handleBrush = new LinearGradientBrush(
                    new Rectangle(handleX, handleY, handleWidth, handleHeight),
                    Color.Gold,
                    Color.DarkGoldenrod,
                    LinearGradientMode.Vertical))
                {
                    g.FillRoundedRectangle(handleBrush, handleX, handleY, handleWidth, handleHeight, 3);
                }
            }
            return bitmap;
        }

        /// <summary>
        /// Fill rounded rectangle helper method
        /// </summary>
        private static void FillRoundedRectangle(this Graphics g, Brush brush,
            int x, int y, int width, int height, int radius)
        {
            using (var path = new GraphicsPath())
            {
                path.AddArc(x, y, radius, radius, 180, 90);
                path.AddArc(x + width - radius, y, radius, radius, 270, 90);
                path.AddArc(x + width - radius, y + height - radius, radius, radius, 0, 90);
                path.AddArc(x, y + height - radius, radius, radius, 90, 90);
                path.CloseAllFigures();
                g.FillPath(brush, path);
            }
        }
    }
}
