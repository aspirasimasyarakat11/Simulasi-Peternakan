using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>Species/breed/sex-specific reference growth curve, interpolated by age.</summary>
    public sealed class GrowthCurve
    {
        private readonly GrowthCurvePoint[] _points;
        public string CurveId { get; }

        public GrowthCurve(string curveId, IEnumerable<GrowthCurvePoint> points)
        {
            if (string.IsNullOrWhiteSpace(curveId)) throw new ArgumentException("Curve ID is required.", nameof(curveId));
            if (points == null) throw new ArgumentNullException(nameof(points));
            _points = points.OrderBy(p => p?.AgeHours ?? -1).ToArray();
            if (_points.Length < 2 || _points.Any(p => p == null))
                throw new ArgumentException("At least two non-null growth points are required.", nameof(points));
            for (int i = 1; i < _points.Length; i++)
                if (_points[i].AgeHours <= _points[i - 1].AgeHours)
                    throw new ArgumentException("Growth point ages must be unique.", nameof(points));
            CurveId = curveId.Trim();
        }

        /// <summary>
        /// Returns the reference average daily gain across an interval fully covered
        /// by this curve. Intervals outside the sourced points are rejected rather
        /// than extrapolated as if they were biological evidence.
        /// </summary>
        public double GetAverageDailyGainKg(long fromAgeHours, long toAgeHours)
        {
            if (fromAgeHours < 0) throw new ArgumentOutOfRangeException(nameof(fromAgeHours));
            if (toAgeHours <= fromAgeHours) throw new ArgumentOutOfRangeException(nameof(toAgeHours));
            if (fromAgeHours < _points[0].AgeHours || toAgeHours > _points[_points.Length - 1].AgeHours)
                throw new ArgumentOutOfRangeException(nameof(fromAgeHours),
                    "Average daily gain requires an interval within the reference curve.");
            double days = (toAgeHours - fromAgeHours) / 24.0;
            return (GetTargetWeightKg(toAgeHours) - GetTargetWeightKg(fromAgeHours)) / days;
        }

        public double GetTargetWeightKg(long ageHours)
        {
            if (ageHours < 0) throw new ArgumentOutOfRangeException(nameof(ageHours));
            if (ageHours <= _points[0].AgeHours) return _points[0].TargetWeightKg;
            if (ageHours >= _points[_points.Length - 1].AgeHours) return _points[_points.Length - 1].TargetWeightKg;

            for (int i = 1; i < _points.Length; i++)
            {
                if (ageHours <= _points[i].AgeHours)
                {
                    var left = _points[i - 1];
                    var right = _points[i];
                    double fraction = (double)(ageHours - left.AgeHours) / (right.AgeHours - left.AgeHours);
                    return left.TargetWeightKg + fraction * (right.TargetWeightKg - left.TargetWeightKg);
                }
            }
            throw new InvalidOperationException("Growth curve interpolation failed.");
        }
    }
}
