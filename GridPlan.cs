using System;
using System.Collections.Generic;

namespace Atlantica.Bim
{
    internal static class GridPlan
    {
        private const double Tolerance = 1e-7;

        internal static List<double[]> Points(List<List<double[]>> loops, double step,
            double shift, double margin, double width, double leg, int limit, double sameRowPitch=0)
        {
            if (!Finite(step) || step <= Tolerance) throw new ArgumentOutOfRangeException(nameof(step));
            if (!Finite(shift) || shift < 0 || shift >= step) throw new ArgumentOutOfRangeException(nameof(shift));
            if (!Finite(margin) || margin < 0) throw new ArgumentOutOfRangeException(nameof(margin));
            if (!Finite(width) || width <= Tolerance) throw new ArgumentOutOfRangeException(nameof(width));
            if (!Finite(leg) || leg <= Tolerance) throw new ArgumentOutOfRangeException(nameof(leg));
            if (limit < 1) throw new ArgumentOutOfRangeException(nameof(limit));

            double minX, minY, maxX, maxY;
            var edges = Edges(loops, out minX, out minY, out maxX, out maxY);
            double halfWidth = width / 2;
            double halfLeg = leg / 2;
            minX += halfWidth + margin;
            maxX -= halfWidth + margin;
            minY += halfLeg + margin;
            maxY -= halfLeg + margin;

            var points = new List<double[]>();
            if (maxX < minX - Tolerance || maxY < minY - Tolerance) return points;

            double rowStep = step;
            int rowCount = AxisCount(maxY - minY, rowStep);
            int columnCount = AxisCount(maxX - minX, step);
            if ((long)rowCount*columnCount>2000000L)
                throw new InvalidOperationException("Слишком много расчетных точек. Проверьте шаг и размеры плиты.");
            double centeredX = minX + ((maxX - minX) - (columnCount - 1) * step) / 2;
            double evenX = centeredX, oddX = centeredX;
            if (rowCount > 1)
            {
                evenX = FirstColumn(centeredX - shift / 2, minX, step);
                oddX = FirstColumn(centeredX + shift / 2, minX, step);
                if (evenX > maxX + Tolerance || oddX > maxX + Tolerance)
                {
                    evenX = oddX = centeredX;
                    // Keep the requested pitch on a single-file strip.
                    rowCount = AxisCount(maxY - minY, rowStep);
                }
            }
            double firstY = minY + ((maxY - minY) - (rowCount - 1) * rowStep) / 2;
            var recentRows = new Queue<List<double[]>>();
            for (int row = 0; row < rowCount; row++)
            {
                double y = firstY + row * rowStep;
                double firstX = row % 2 == 0 ? evenX : oddX;

                while (recentRows.Count > 0 && y - recentRows.Peek()[0][1] >= leg - Tolerance)
                    recentRows.Dequeue();

                var accepted = new List<double[]>();
                for (int column = 0; column <= columnCount; column++)
                {
                    double x = firstX + column * step;
                    if (x > maxX + Tolerance) break;
                    if (!Fits(edges, x, y, halfWidth, halfLeg, margin)) continue;

                    // Report incompatible spacing rather than create a partial pattern.
                    // Opposite feet of the support lie on separate parallel lines within one row.
                    if (Overlaps(accepted, x, sameRowPitch>0?sameRowPitch:width)) throw new InvalidOperationException("Недостаточный шаг. Опоры пересекаются в плане.");
                    foreach (var previous in recentRows)
                    {
                        if (Overlaps(previous, x, width)) throw new InvalidOperationException("Недостаточный шаг. Опоры пересекаются в плане.");
                    }
                    if (points.Count == limit) throw new InvalidOperationException("Слишком много расчетных позиций. Проверьте единицы шага.");
                    var point = new[] { x, y };
                    accepted.Add(point);
                    points.Add(point);
                }
                if (accepted.Count > 0) recentRows.Enqueue(accepted);
            }
            return points;
        }

        private static bool Finite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static int AxisCount(double span, double step)
        {
            double count = Math.Floor((span + Tolerance) / step) + 1;
            if (!Finite(count) || count >= int.MaxValue)
                throw new InvalidOperationException("Слишком много рядов. Проверьте шаг и контуры плиты.");
            return Math.Max(1, (int)count);
        }

        private static double FirstColumn(double anchor, double min, double step)
        {
            return anchor + Math.Ceiling((min - anchor - Tolerance) / step) * step;
        }

        private static List<Edge> Edges(List<List<double[]>> loops, out double minX, out double minY,
            out double maxX, out double maxY)
        {
            if (loops == null || loops.Count == 0) throw new ArgumentException("Не найден контур плиты.", nameof(loops));
            minX = minY = double.PositiveInfinity;
            maxX = maxY = double.NegativeInfinity;
            var edges = new List<Edge>();
            foreach (var loop in loops)
            {
                if (loop == null || loop.Count < 3) throw new ArgumentException("У контура плиты меньше трех вершин.", nameof(loops));
                foreach (var vertex in loop)
                {
                    if (vertex == null || vertex.Length < 2 || !Finite(vertex[0]) || !Finite(vertex[1]))
                        throw new ArgumentException("Недопустимые координаты контура.", nameof(loops));
                    minX = Math.Min(minX, vertex[0]);
                    minY = Math.Min(minY, vertex[1]);
                    maxX = Math.Max(maxX, vertex[0]);
                    maxY = Math.Max(maxY, vertex[1]);
                }

                double areaTwice = 0;
                var origin = loop[0];
                for (int i = 0; i < loop.Count; i++)
                {
                    var a = loop[i];
                    var b = loop[(i + 1) % loop.Count];
                    areaTwice += (a[0] - origin[0]) * (b[1] - origin[1]) - (a[1] - origin[1]) * (b[0] - origin[0]);
                    if (a[0] != b[0] || a[1] != b[1]) edges.Add(new Edge(a, b));
                }
                if (!Finite(areaTwice) || Math.Abs(areaTwice) <= Tolerance * Tolerance)
                    throw new ArgumentException("Противоречивая площадь контура плиты.", nameof(loops));
            }
            return edges;
        }

        private static bool Fits(List<Edge> edges, double x, double y, double halfWidth, double halfLeg, double margin)
        {
            bool inside = false;
            double left = x - halfWidth, right = x + halfWidth;
            double bottom = y - halfLeg, top = y + halfLeg;
            double clearance = Math.Max(0, margin - Tolerance);
            foreach (var edge in edges)
            {
                // Odd/even containment is independent of loop order and winding.
                if ((edge.Ay > y) != (edge.By > y) && x < edge.Ax + (y - edge.Ay) * edge.Dx / edge.Dy)
                    inside = !inside;

                if (Math.Max(edge.Ax, edge.Bx) < left - clearance || Math.Min(edge.Ax, edge.Bx) > right + clearance ||
                    Math.Max(edge.Ay, edge.By) < bottom - clearance || Math.Min(edge.Ay, edge.By) > top + clearance)
                    continue;

                // A boundary inside the footprint also catches a hole enclosed by it.
                if (Intersects(edge, left + Tolerance, right - Tolerance, bottom + Tolerance, top - Tolerance))
                    return false;
                if (clearance > 0 && DistanceSquared(edge, left, right, bottom, top) < clearance * clearance)
                    return false;
            }
            return inside;
        }

        private static bool Intersects(Edge edge, double left, double right, double bottom, double top)
        {
            double entry = 0, exit = 1;
            return left <= right && bottom <= top && Clip(edge.Ax, edge.Dx, left, right, ref entry, ref exit) &&
                Clip(edge.Ay, edge.Dy, bottom, top, ref entry, ref exit);
        }

        private static bool Clip(double start, double delta, double min, double max, ref double entry, ref double exit)
        {
            if (delta == 0) return start >= min && start <= max;
            double t1 = (min - start) / delta, t2 = (max - start) / delta;
            entry = Math.Max(entry, Math.Min(t1, t2));
            exit = Math.Min(exit, Math.Max(t1, t2));
            return entry <= exit;
        }

        private static double DistanceSquared(Edge edge, double left, double right, double bottom, double top)
        {
            if (Intersects(edge, left, right, bottom, top)) return 0;
            double best = Math.Min(ToRectangleSquared(edge.Ax, edge.Ay, left, right, bottom, top),
                ToRectangleSquared(edge.Bx, edge.By, left, right, bottom, top));
            best = Math.Min(best, ToEdgeSquared(edge, left, bottom));
            best = Math.Min(best, ToEdgeSquared(edge, left, top));
            best = Math.Min(best, ToEdgeSquared(edge, right, bottom));
            return Math.Min(best, ToEdgeSquared(edge, right, top));
        }

        private static double ToRectangleSquared(double x, double y, double left, double right, double bottom, double top)
        {
            double dx = Math.Max(0, Math.Max(left - x, x - right));
            double dy = Math.Max(0, Math.Max(bottom - y, y - top));
            return dx * dx + dy * dy;
        }

        private static double ToEdgeSquared(Edge edge, double x, double y)
        {
            double dx = x - edge.Ax, dy = y - edge.Ay;
            double projection = (dx * edge.Dx + dy * edge.Dy) / (edge.Dx * edge.Dx + edge.Dy * edge.Dy);
            double t = Math.Max(0, Math.Min(1, projection));
            dx -= t * edge.Dx;
            dy -= t * edge.Dy;
            return dx * dx + dy * dy;
        }

        private static bool Overlaps(List<double[]> row, double x, double width)
        {
            double min = x - width + Tolerance, max = x + width - Tolerance;
            int low = 0, high = row.Count;
            while (low < high)
            {
                int mid = low + (high - low) / 2;
                if (row[mid][0] <= min) low = mid + 1;
                else high = mid;
            }
            return low < row.Count && row[low][0] < max;
        }

        private struct Edge
        {
            internal readonly double Ax, Ay, Bx, By, Dx, Dy;

            internal Edge(double[] a, double[] b)
            {
                Ax = a[0]; Ay = a[1]; Bx = b[0]; By = b[1];
                Dx = Bx - Ax; Dy = By - Ay;
            }
        }
    }
}
