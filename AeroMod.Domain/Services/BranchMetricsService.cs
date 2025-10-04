using System;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Пересчитывает производные параметры выработки.
    /// </summary>
    public class BranchMetricsService : IBranchMetricsService
    {
        public void Recalculate(Branch branch, Node? startNode, Node? endNode)
        {
            if (branch == null)
                throw new ArgumentNullException(nameof(branch));

            var length = CalculateLength(branch, startNode, endNode);
            var slope = CalculateSlope(branch, startNode, endNode);
            var width = Math.Max(branch.CrossSectionWidth, 0.0);
            var height = Math.Max(branch.CrossSectionHeight, 0.0);

            var area = branch.CrossSectionArea;
            if (width > 0.0 && height > 0.0)
            {
                area = width * height;
            }

            if (area <= 0.0)
                area = Math.Max(branch.CrossSectionArea, 0.0);

            branch.CrossSectionArea = area;

            var calculatedPerimeter = CalculatePerimeter(area, width, height, branch);
            branch.CalculatedPerimeter = calculatedPerimeter;

            if (branch.Perimeter <= 0.0)
                branch.Perimeter = calculatedPerimeter;

            branch.Length = length;
            branch.SlopeAngle = slope;

            if (branch.CrossSectionArea > 0)
            {
                if (branch.QFact > 0)
                {
                    var velocity = branch.QFact / branch.CrossSectionArea;
                    branch.AirVelocity = velocity;
                }

                branch.QCalc = branch.AirVelocity * branch.CrossSectionArea;
            }

            var perimeterToUse = branch.Perimeter > 0 ? branch.Perimeter : calculatedPerimeter;
            if (branch.CrossSectionArea > 0 && perimeterToUse > 0)
            {
                var hydraulicDiameter = 4 * branch.CrossSectionArea / perimeterToUse;
                if (hydraulicDiameter > 0)
                {
                    branch.HydraulicDiameter = hydraulicDiameter;
                    if (length > 0)
                        branch.ResistanceCalc = length / Math.Pow(hydraulicDiameter, 4);
                }
            }

            branch.Depression = branch.ResistanceCalc * Math.Pow(branch.QCalc, 2);
            branch.LastUpdated = DateTime.UtcNow;
        }

        private static double CalculateLength(Branch branch, Node? startNode, Node? endNode)
        {
            if (startNode == null || endNode == null)
                return branch.Length;

            var dx = endNode.X - startNode.X;
            var dy = endNode.Y - startNode.Y;
            var dz = endNode.Z - startNode.Z;
            var length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            return double.IsFinite(length) ? length : branch.Length;
        }

        private static double CalculateSlope(Branch branch, Node? startNode, Node? endNode)
        {
            if (startNode == null || endNode == null)
                return branch.SlopeAngle;

            var dz = endNode.Z - startNode.Z;
            var horizontal = Math.Sqrt(Math.Pow(endNode.X - startNode.X, 2) + Math.Pow(endNode.Y - startNode.Y, 2));
            if (horizontal <= double.Epsilon)
                return 0;

            var angle = Math.Atan2(dz, horizontal) * 180 / Math.PI;
            return double.IsFinite(angle) ? angle : branch.SlopeAngle;
        }

        private static double CalculatePerimeter(double area, double width, double height, Branch branch)
        {
            if (width > 0.0 && height > 0.0)
                return 2 * (width + height);

            if (area <= 0.0)
                return branch.Perimeter;

            static double EstimateRectangular(double areaValue, double aspect)
            {
                var width = Math.Sqrt(areaValue * aspect);
                var height = width / aspect;
                return 2 * (width + height);
            }

            double perimeter = branch.Shape switch
            {
                BranchShape.Circular => 2 * Math.Sqrt(Math.PI * area),
                BranchShape.Rectangular => EstimateRectangular(area, 1.0),
                BranchShape.Arched => EstimateRectangular(area, 1.5),
                BranchShape.Vaulted => EstimateRectangular(area, 1.8),
                BranchShape.Trapezoidal => EstimateRectangular(area, 1.6),
                BranchShape.Polygonal => EstimateRectangular(area, 1.2),
                _ => EstimateRectangular(area, 1.0)
            };

            if (branch.Shape == BranchShape.Trapezoidal)
            {
                var baseWidth = Math.Sqrt(area);
                var trapezoidHeight = area / baseWidth;
                var semiCircumference = Math.PI * baseWidth / 2;
                perimeter = baseWidth + 2 * trapezoidHeight + semiCircumference;
            }

            return double.IsFinite(perimeter) ? perimeter : branch.Perimeter;
        }
    }
}
