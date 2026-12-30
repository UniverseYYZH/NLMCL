using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using NLMCL.App.Services;
using System.Windows.Input;
using NLMCL.Core;
using NLMCL.Core.Pcl;
using Xunit;

namespace NLMCL.Tests
{
    public sealed class MainWindowScaleTests
    {
        [Fact]
        public void Requested_scale_reaches_the_controls_and_overflow_remains_accessible()
        {
            // WPF permits only one Application per AppDomain. Other STA tests create their own.
            AppDomain domain = AppDomain.CreateDomain("NLMCL scale", null, AppDomain.CurrentDomain.SetupInformation);
            try
            {
                domain.DoCallBack(RunInIsolation);
            }
            finally
            {
                AppDomain.Unload(domain);
            }
        }

        private static void RunInIsolation()
        {
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    CheckLayout();
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) throw new InvalidOperationException(failure.ToString());
        }

        private static void CheckLayout()
        {
            Application.ResourceAssembly = typeof(NLMCL.App.MainWindow).Assembly;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var paths = new AppPaths(Path.Combine(Path.GetTempPath(), "nlmcl-scale-" + Guid.NewGuid().ToString("N")));
            var vm = TestSupport.CreateMain(new PclVersionCatalog(), paths);
            var window = new NLMCL.App.MainWindow(vm);
            app.MainWindow = window;
            var appearance = new AppearanceService();
            var root = (FrameworkElement)window.Content;
            foreach (Size size in new[] { new Size(1180, 780), new Size(980, 620) })
            {
                window.Width = size.Width;
                window.Height = size.Height;
                foreach (double scale in new[] { 1.5, 1.25, 1.6, 1.0, 0.8 })
                {
                    string theme = scale == 1.5 ? "dark" : scale == 1.6 ? "highcontrast" : "light";
                    appearance.ApplyTheme(theme);
                    appearance.ApplyScale(scale);
                    root.Measure(size);
                    root.Arrange(new Rect(size));
                    root.UpdateLayout();

                    var title = Descendants<TextBlock>(root).First(t => t.Text == "今天去哪个世界？");
                    // Include both the content's LayoutTransform and every transform below it.
                    var local = title.TransformToAncestor(root).TransformBounds(new Rect(0, 0, 100, 100));
                    var actual = (VisualTreeHelper.GetTransform(root) ?? Transform.Identity).TransformBounds(local);
                    Assert.True(Math.Abs(actual.Width - 100 * scale) < 0.1 && Math.Abs(actual.Height - 100 * scale) < 0.1,
                        $"{size} requested {scale:P0}, rendered {actual.Width:F2}% by {actual.Height:F2}%");
                    var viewer = Assert.IsType<ScrollViewer>(root);
                    Assert.Equal(theme == "dark" ? "#FF171619" : theme == "highcontrast" ? "#FF101317" : "#FFF6F5F3",
                        viewer.Background.ToString());
                    Assert.Equal(size.Width / scale < 896, viewer.ScrollableWidth > 0);
                    Assert.Equal(size.Height / scale < 564, viewer.ScrollableHeight > 0);
                    Assert.Equal(viewer.ScrollableWidth > 0, viewer.ComputedHorizontalScrollBarVisibility == Visibility.Visible);
                    Assert.Equal(viewer.ScrollableHeight > 0, viewer.ComputedVerticalScrollBarVisibility == Visibility.Visible);
                    AssertScrollBar(viewer, "PART_HorizontalScrollBar", viewer.ScrollableWidth > 0);
                    AssertScrollBar(viewer, "PART_VerticalScrollBar", viewer.ScrollableHeight > 0);
                    viewer.ScrollToEnd();
                    viewer.ScrollToRightEnd();
                    root.UpdateLayout();
                    Assert.Equal(viewer.ScrollableWidth, viewer.HorizontalOffset, 1);
                    Assert.Equal(viewer.ScrollableHeight, viewer.VerticalOffset, 1);
                    var buttons = Descendants<Button>(root).ToArray();
                    var nav = buttons.Where(b => b.Command == vm.SelectSectionCommand && b.ActualWidth > 0).ToArray();
                    Assert.Equal(vm.TopNavigation.Count, nav.Length);
                    var scan = buttons.First(b => Equals(b.Content, "扫描世界"));
                    var launch = buttons.First(b => Equals(b.Content, "▶  继续游戏"));
                    var delete = buttons.First(b => Equals(b.Content, "删除实例") && b.ActualWidth > 0);
                    CheckReachable(root, title);
                    CheckReachable(root, delete);
                    foreach (Button button in nav.Concat(new[] { scan, launch }))
                    {
                        Assert.True(button.Focusable);
                        Assert.True(button.IsTabStop);
                        Assert.NotNull(button.FocusVisualStyle);
                        FocusManager.SetFocusedElement(window, button);
                        Assert.Same(button, FocusManager.GetFocusedElement(window));
                        CheckReachable(root, button);
                    }
                }
            }
            window.Close();
            app.Shutdown();
        }

        private static void AssertScrollBar(ScrollViewer viewer, string name, bool expected)
        {
            var bar = Assert.IsType<ScrollBar>(viewer.Template.FindName(name, viewer));
            Assert.Equal(expected, bar.Visibility == Visibility.Visible);
            if (!expected) return;
            var thumb = Assert.Single(Descendants<Thumb>(bar));
            Assert.True(thumb.ActualWidth > 0 && thumb.ActualHeight > 0 && thumb.IsHitTestVisible);
        }

        private static void CheckReachable(FrameworkElement root, FrameworkElement target)
        {
            target.BringIntoView(new Rect(target.RenderSize));
            root.UpdateLayout();
            // Commit the offscreen visual tree before hit testing, without retaining screenshots.
            new System.Windows.Media.Imaging.RenderTargetBitmap(1, 1, 96, 96, PixelFormats.Pbgra32).Render(root);
            var bounds = target.TransformToAncestor(root).TransformBounds(new Rect(target.RenderSize));
            Assert.True(bounds.Width > 0 && bounds.Height > 0);
            var viewport = (ScrollViewer)root;
            Assert.True(new Rect(-1, -1, viewport.ViewportWidth + 2, viewport.ViewportHeight + 2).Contains(bounds),
                $"{target} {bounds} outside {root.RenderSize}");
            if (target is not Button) return;
            var center = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
            DependencyObject? hit = null;
            VisualTreeHelper.HitTest(root,
                item => item is UIElement ui && (!ui.IsHitTestVisible || ui.Visibility != Visibility.Visible)
                    ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue,
                result => { hit = result.VisualHit; return HitTestResultBehavior.Stop; },
                new PointHitTestParameters(center));
            Assert.True(hit == target || (hit != null && target.IsAncestorOf(hit)),
                $"{target} {bounds} hit {hit} parent {(hit == null ? null : VisualTreeHelper.GetParent(hit))} at {center}, root {root.RenderSize}");
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) yield return match;
                foreach (T nested in Descendants<T>(child)) yield return nested;
            }
        }
    }
}
