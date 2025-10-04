using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using AeroMod.UI.Services;
using AeroMod.UI.ViewModels;
using HelixToolkit.Wpf;

namespace AeroMod.UI.Views
{
    public partial class Graph3DView : UserControl
    {
        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out NativePoint lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        private readonly List<BillboardTextVisual3D> _labelVisuals = new();
        private readonly HashSet<Key> _pressedKeys = new();
        private bool _isCapturing;
        private DateTime _lastFrame = DateTime.UtcNow;
        private Graph3DViewModel? _attachedViewModel;
        private NativePoint _savedCursorScreenPosition;
        private bool _cursorPositionStored;

        public Graph3DView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            DataContextChanged += OnDataContextChanged;
        }

        private Graph3DViewModel? ViewModel => DataContext as Graph3DViewModel;

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            AttachToViewModel(ViewModel);
            CompositionTarget.Rendering += OnRendering;
            Focusable = true;
            Viewport.Focus();
            UpdateCamera();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            CompositionTarget.Rendering -= OnRendering;
            EndFlightCapture();
            AttachToViewModel(null);
            ClearLabels();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachToViewModel(e.NewValue as Graph3DViewModel);
            UpdateLabels();
            UpdateCamera();
        }

        private void AttachToViewModel(Graph3DViewModel? newVm)
        {
            if (_attachedViewModel != null)
                _attachedViewModel.PropertyChanged -= OnViewModelPropertyChanged;

            _attachedViewModel = newVm;

            if (_attachedViewModel != null)
                _attachedViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Graph3DViewModel.SceneRoot) || e.PropertyName == nameof(Graph3DViewModel.Labels))
            {
                Dispatcher.Invoke(UpdateLabels);
            }
            else if (e.PropertyName == nameof(Graph3DViewModel.Camera))
            {
                Dispatcher.Invoke(UpdateCamera);
            }
            else if (e.PropertyName == nameof(Graph3DViewModel.FlightMode) && (ViewModel?.FlightMode == false))
            {
                Dispatcher.Invoke(EndFlightCapture);
            }
        }

        private void UpdateCamera()
        {
            if (ViewModel?.Camera != null)
                Viewport.Camera = ViewModel.Camera;
        }

        private void CenterCursor()
        {
            if (!IsLoaded || Viewport.ActualWidth <= 0 || Viewport.ActualHeight <= 0)
                return;

            var screenPoint = Viewport.PointToScreen(new Point(Viewport.ActualWidth / 2, Viewport.ActualHeight / 2));
            SetCursorPos((int)Math.Round(screenPoint.X), (int)Math.Round(screenPoint.Y));
        }

        private void BeginFlightCapture()
        {
            if (_isCapturing)
                return;

            _cursorPositionStored = GetCursorPos(out _savedCursorScreenPosition);
            _isCapturing = true;
            Mouse.OverrideCursor = Cursors.None;
            Viewport.CaptureMouse();
            CenterCursor();
        }

        private void EndFlightCapture()
        {
            if (!_isCapturing)
                return;

            _isCapturing = false;
            Viewport.ReleaseMouseCapture();
            Mouse.OverrideCursor = null;
            if (_cursorPositionStored)
            {
                SetCursorPos(_savedCursorScreenPosition.X, _savedCursorScreenPosition.Y);
                _cursorPositionStored = false;
            }
        }

        private void UpdateLabels()
        {
            ClearLabels();
            if (ViewModel == null)
                return;

            foreach (var label in ViewModel.Labels)
            {
                var visual = new BillboardTextVisual3D
                {
                    Text = label.Text,
                    Position = label.Position,
                    Foreground = new SolidColorBrush(label.Color),
                    Background = new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)),
                    FontWeight = FontWeights.SemiBold,
                    Padding = new Thickness(3),
                    Height = 14
                };
                Viewport.Children.Add(visual);
                _labelVisuals.Add(visual);
            }
        }

        private void ClearLabels()
        {
            foreach (var visual in _labelVisuals)
                Viewport.Children.Remove(visual);
            _labelVisuals.Clear();
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            if (ViewModel?.FlightMode != true || ViewModel.Camera == null)
                return;

            var now = DateTime.UtcNow;
            var delta = (now - _lastFrame).TotalSeconds;
            _lastFrame = now;

            var move = new Vector3D();
            var camera = ViewModel.Camera;
            var look = camera.LookDirection;
            look.Normalize();
            var up = camera.UpDirection;
            up.Normalize();
            var right = Vector3D.CrossProduct(look, up);
            right.Normalize();

            if (_pressedKeys.Contains(Key.W)) move += look;
            if (_pressedKeys.Contains(Key.S)) move -= look;
            if (_pressedKeys.Contains(Key.A)) move -= right;
            if (_pressedKeys.Contains(Key.D)) move += right;
            if (_pressedKeys.Contains(Key.Q)) move -= up;
            if (_pressedKeys.Contains(Key.E)) move += up;

            if (move.LengthSquared <= double.Epsilon)
                return;

            move.Normalize();
            var speed = ViewModel.CameraSpeed;
            if (_pressedKeys.Contains(Key.LeftShift)) speed *= 2;
            move *= speed * delta;

            camera.Position += move;
            camera.LookDirection += move;
        }

        private void Viewport_OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (ViewModel == null) return;

            if (e.ChangedButton == MouseButton.Right && ViewModel.FlightMode)
            {
                BeginFlightCapture();
                return;
            }

            if (e.ChangedButton == MouseButton.Left)
            {
                var hit = HitTest(e.GetPosition(Viewport));
                if (!ViewModel.TrySelectModel(hit))
                {
                    ViewModel.TrySelectModel(null);
                }
            }
        }

        private void Viewport_OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Right)
                EndFlightCapture();
        }

        private void Viewport_OnMouseMove(object sender, MouseEventArgs e)
        {
            if (ViewModel?.Camera == null)
                return;

            var position = e.GetPosition(Viewport);

            if (_isCapturing && ViewModel.FlightMode)
            {
                var center = new Point(Viewport.ActualWidth / 2, Viewport.ActualHeight / 2);
                var delta = position - center;
                if (Math.Abs(delta.X) > double.Epsilon || Math.Abs(delta.Y) > double.Epsilon)
                {
                    RotateCamera(ViewModel.Camera, delta.X, delta.Y);
                    CenterCursor();
                }
            }
            else
            {
                UpdateTooltip(position);
            }
        }

        private void Viewport_OnKeyDown(object sender, KeyEventArgs e)
        {
            _pressedKeys.Add(e.Key);
        }

        private void Viewport_OnKeyUp(object sender, KeyEventArgs e)
        {
            _pressedKeys.Remove(e.Key);
        }

        private GeometryModel3D? HitTest(Point position)
        {
            var hits = Viewport.Viewport.FindHits(position);
            var first = hits.FirstOrDefault(h => h.Model is GeometryModel3D);
            return first?.Model as GeometryModel3D;
        }

        private void UpdateTooltip(Point position)
        {
            if (ViewModel?.Scene == null)
            {
                ToolTipService.SetToolTip(Viewport, null);
                return;
            }

            var model = HitTest(position);
            if (model != null && ViewModel.Scene.Metadata.TryGetValue(model, out var info))
            {
                ToolTipService.SetToolTip(Viewport, info.Tooltip);
            }
            else
            {
                ToolTipService.SetToolTip(Viewport, null);
            }
        }

        private static void RotateCamera(PerspectiveCamera camera, double deltaX, double deltaY)
        {
            var yaw = deltaX * 0.4;
            var pitch = deltaY * 0.4;

            var look = camera.LookDirection;
            var up = camera.UpDirection;
            look.Normalize();
            up.Normalize();

            var yawRotation = new Quaternion(up, yaw);
            var yawMatrix = Matrix3D.Identity;
            yawMatrix.Rotate(yawRotation);
            look = yawMatrix.Transform(look);

            var right = Vector3D.CrossProduct(look, up);
            right.Normalize();

            var pitchRotation = new Quaternion(right, -pitch);
            var pitchMatrix = Matrix3D.Identity;
            pitchMatrix.Rotate(pitchRotation);
            var newLook = pitchMatrix.Transform(look);

            if (Math.Abs(Vector3D.DotProduct(newLook, up)) > 0.98)
                return;

            camera.LookDirection = newLook;
            var newUp = Vector3D.CrossProduct(right, newLook);
            newUp.Normalize();
            camera.UpDirection = newUp;
        }
    }
}
