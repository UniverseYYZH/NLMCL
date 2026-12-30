using System;
using System.Diagnostics;
using System.Threading;
using NLMCL.Abstractions;

namespace NLMCL.App.ViewModels
{
    /// <summary>每次安装独享一个接收器。合并并发上报，完成状态由调用方在校验后写入。</summary>
    internal sealed class UiInstallProgress : IProgress<InstallProgress>, IProgress<double>, IDisposable
    {
        private readonly object _gate = new object();
        private readonly Action<InstallProgress> _apply;
        private readonly SynchronizationContext? _context;
        private readonly Func<long> _milliseconds;
        private long _next;
        private double _percent;
        private bool _posted;
        private bool _closed;
        private InstallProgress? _latest;

        public UiInstallProgress(Action<InstallProgress> apply, Func<long>? clock = null,
            SynchronizationContext? context = null)
        {
            _apply = apply;
            _context = context ?? SynchronizationContext.Current;
            var watch = Stopwatch.StartNew();
            _milliseconds = clock ?? (() => watch.ElapsedMilliseconds);
        }

        public void Report(double ratio) => Report(new InstallProgress(string.Empty, ratio * 100, 0));

        public void Report(InstallProgress value)
        {
            lock (_gate)
            {
                if (_closed || double.IsNaN(value.Percent) || double.IsInfinity(value.Percent)) return;
                _percent = Math.Max(_percent, Math.Min(99, value.Percent));
                if (!_posted && _milliseconds() < _next) return;
                _latest = value;
                if (_posted) return;
                _posted = true;
            }

            if (_context == null || SynchronizationContext.Current == _context) Publish();
            else _context.Post(_ => Publish(), null);
        }

        private void Publish()
        {
            lock (_gate)
            {
                if (_closed) return;
                _posted = false;
                _next = _milliseconds() + 200;
                InstallProgress value = _latest!;
                _apply(new InstallProgress(value.Stage, _percent, value.BytesPerSecond,
                    value.BytesReceived, value.BytesTotal));
            }
        }

        public void Dispose()
        {
            lock (_gate) _closed = true;
        }
    }
}
