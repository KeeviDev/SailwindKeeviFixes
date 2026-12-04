using System.Collections.Generic;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Places the pieces of items one kind of tool cuts or chops: firewood in a neat pile where the item stood, other
    /// pieces in a row through the item's centre.
    /// </summary>
    internal sealed class CutPieces
    {
        /// <summary>Space, in metres, left between pieces in a row.</summary>
        private const float PieceGap = 0.01f;

        /// <summary>Spacing, in metres, of pieces in a row without a collider.</summary>
        private const float GameSpacing = 0.02f;

        /// <summary>Space, in metres, left between the columns of a pile and the pieces of its bottom layer.</summary>
        private const float PileGap = 0.001f;

        /// <summary>Space, in metres, left between the layers of a pile.</summary>
        private const float LayerGap = 0.005f;

        /// <summary>Height, in metres, a pile starts above the surface the cut item stood on.</summary>
        private const float PileLift = 0.02f;

        /// <summary>
        /// How steep an axis may be, as the cosine of its angle to the vertical, and still count as level.
        /// </summary>
        private const float MaxLevelAxisSlope = 0.7f;

        /// <summary>
        /// How close two axes may lie to the pieces' long side, as cosines, and still count as equal.
        /// </summary>
        private const float SameDirectionTolerance = 0.1f;

        /// <summary>The pieces registered during the current cut, in the order they were made.</summary>
        private readonly List<Transform> pieces = new List<Transform>();

        /// <summary>The item being cut, or null outside a cut the fix handles.</summary>
        private ShipItem cutItem;

        /// <summary>The tool doing the cut.</summary>
        private ShipItem tool;

        /// <summary>The up direction of the surface the cut item stood on when the cut began.</summary>
        private Vector3 surfaceUp;

        /// <summary>
        /// Starts collecting the pieces registered while <paramref name="cuttingTool"/> cuts or chops
        /// <paramref name="target"/>, or collects none when <paramref name="target"/> is null or not sold.
        /// </summary>
        public void BeforeCut(ShipItem cuttingTool, ShipItem target)
        {
            LeavePieces();
            tool = cuttingTool;
            if (target == null || !target.sold)
                return;

            surfaceUp = SurfaceUp(target);
            cutItem = target;
        }

        /// <summary>Ends the current cut without placing its pieces.</summary>
        public void LeavePieces()
        {
            pieces.Clear();
            cutItem = null;
            tool = null;
        }

        /// <summary>Collects an item registered for saving during a cut as one of its pieces.</summary>
        public void OnRegistered(SaveablePrefab prefab)
        {
            if (cutItem == null || prefab == null || prefab.gameObject == cutItem.gameObject
                || (tool != null && prefab.gameObject == tool.gameObject) || pieces.Contains(prefab.transform))
                return;

            pieces.Add(prefab.transform);
        }

        /// <summary>
        /// Lays out the pieces collected during the cut and ends the cut, also when laying them out throws.
        /// </summary>
        public void AfterCut()
        {
            try
            {
                if (cutItem == null || pieces.Count == 0)
                    return;

                if (AreFirewood())
                    Pile();
                else
                    Place();
            }
            finally
            {
                LeavePieces();
            }
        }

        private bool AreFirewood()
        {
            foreach (Transform piece in pieces)
            {
                if (piece != null && piece.GetComponent<ShipItemStoveFuel>() == null)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Lays the pieces level, each rolled about its length at random as the game does, in a pile just above the
        /// surface the cut item stood on: side by side across the item's longest level side and end to end along it,
        /// as far as the item reaches, each layer above lying in the gaps of the one below.
        /// </summary>
        private void Pile()
        {
            Frame frame = FrameOf(cutItem.transform, surfaceUp);
            Quaternion lying = Quaternion.LookRotation(frame.Up, frame.Across);
            var widths = new float[pieces.Count];
            float length = 0f;
            float height = 0f;
            for (int i = 0; i < pieces.Count; i++)
            {
                Transform piece = pieces[i];
                if (piece == null)
                    continue;

                piece.rotation = lying * Quaternion.Euler(Random.Range(0f, 360f), 0f, 0f);
                Box box;
                if (!TryGetBox(piece, out box))
                    continue;

                widths[i] = box.Extent(piece, frame.Across);
                length = Mathf.Max(length, box.Extent(piece, frame.Along));
                height = Mathf.Max(height, box.Extent(piece, frame.Up));
            }

            List<Slot> slots = Slots(widths, length, frame);
            float baseRise = SupportRise(frame, slots, length);
            foreach (Slot slot in slots)
            {
                Transform piece = pieces[slot.Piece];
                if (piece == null)
                    continue;

                float rise = baseRise + PileLift + height * 0.5f + slot.Layer * (height + LayerGap);
                Box box;
                Vector3 pivotToCenter = TryGetBox(piece, out box)
                    ? piece.TransformPoint(box.Center) - piece.position
                    : Vector3.zero;
                piece.position = frame.At(slot.Along, slot.Across, rise) - pivotToCenter;
            }
        }

        /// <summary>
        /// Returns where each piece of a pile goes over the item <paramref name="frame"/> describes, from each piece's
        /// width across the item and the longest piece's <paramref name="length"/>.
        /// </summary>
        private static List<Slot> Slots(float[] widths, float length, Frame frame)
        {
            int columns = Fitting(frame.Length, length, PileGap);
            List<List<int>> stacks = Stack(widths, columns, frame.Width);
            var slots = new List<Slot>();
            for (int column = 0; column < stacks.Count; column++)
            {
                float along = (column - (stacks.Count - 1) * 0.5f) * (length + PileGap);
                List<float> below = null;
                int layer = 0;
                for (int start = 0; start < stacks[column].Count; layer++)
                {
                    int count = below == null ? RowSize(widths, stacks[column], start, frame.Width)
                        : Mathf.Min(Mathf.Max(1, below.Count - 1), stacks[column].Count - start);
                    float[] rowWidths = RowWidths(widths, stacks[column], start, count);
                    List<float> centers = below == null ? SideBySide(rowWidths) : Between(below, rowWidths);
                    for (int k = 0; k < count; k++)
                        slots.Add(new Slot(stacks[column][start + k], along, centers[k], layer));

                    below = centers;
                    start += count;
                }
            }

            return slots;
        }

        /// <summary>
        /// Returns how far above the floor point of <paramref name="frame"/> the highest surface lies right under the
        /// cut item, below the middle and both ends of the bottom layer's pieces within the item's outline, and at
        /// least 0.
        /// </summary>
        private float SupportRise(Frame frame, List<Slot> slots, float length)
        {
            const float AboveUnderside = 0.05f;
            const float EdgeMargin = 0.01f;
            float halfLength = Mathf.Max(0f, frame.Length * 0.5f - EdgeMargin);
            float halfWidth = Mathf.Max(0f, frame.Width * 0.5f - EdgeMargin);
            float highest = 0f;
            foreach (Slot slot in slots)
            {
                if (slot.Layer > 0)
                    continue;

                foreach (float end in new[] { -0.5f, 0f, 0.5f })
                {
                    float along = Mathf.Clamp(slot.Along + end * length, -halfLength, halfLength);
                    float across = Mathf.Clamp(slot.Across, -halfWidth, halfWidth);
                    Vector3 underside;
                    float start = AboveUnderside + (TryGetLowestCollider(
                        cutItem.transform,
                        frame.At(along, across, frame.Bottom),
                        frame.Up,
                        frame.Height,
                        out underside) ? frame.RiseOf(underside) : 0f);
                    if (start <= highest)
                        continue;

                    var ray = new Ray(frame.At(along, across, start), -frame.Up);
                    foreach (RaycastHit hit in Physics.RaycastAll(
                        ray,
                        start - highest,
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                    {
                        float rise = frame.RiseOf(hit.point);
                        if (rise > highest && !IsOwnCollider(hit.collider))
                            highest = rise;
                    }
                }
            }

            return highest;
        }

        /// <summary>
        /// Returns whether <paramref name="collider"/> belongs to the cut item, its physics twin, one of its pieces or
        /// the player.
        /// </summary>
        private bool IsOwnCollider(Collider collider)
        {
            Transform hit = collider.transform;
            ItemRigidbody twin = cutItem.itemRigidbodyC;
            if (hit.IsChildOf(cutItem.transform) || (twin != null && hit.IsChildOf(twin.transform))
                || collider.GetComponentInParent<CharacterController>() != null)
                return true;

            foreach (Transform piece in pieces)
            {
                if (piece != null && hit.IsChildOf(piece))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Shares the pieces among <paramref name="columns"/> stacks, filling each stack's bottom row up to
        /// <paramref name="room"/> before the next stack and then topping them up in turn.
        /// </summary>
        private static List<List<int>> Stack(float[] widths, int columns, float room)
        {
            var stacks = new List<List<int>>();
            var all = new List<int>();
            for (int i = 0; i < widths.Length; i++)
                all.Add(i);

            int next = 0;
            while (next < all.Count && stacks.Count < columns)
            {
                int count = RowSize(widths, all, next, room);
                stacks.Add(all.GetRange(next, count));
                next += count;
            }

            for (int column = 0; next < all.Count; column = (column + 1) % stacks.Count)
            {
                stacks[column].Add(all[next]);
                next++;
            }

            return stacks;
        }

        /// <summary>
        /// Returns how many of <paramref name="order"/>'s pieces from <paramref name="start"/> fit side by side in
        /// <paramref name="room"/>, and at least one.
        /// </summary>
        private static int RowSize(float[] widths, List<int> order, int start, float room)
        {
            float used = 0f;
            int count = 0;
            while (start + count < order.Count)
            {
                float next = used + widths[order[start + count]] + (count > 0 ? PileGap : 0f);
                if (count > 0 && next > room)
                    break;

                used = next;
                count++;
            }

            return Mathf.Max(1, count);
        }

        /// <summary>
        /// Returns the widths of the <paramref name="count"/> pieces of <paramref name="order"/> from
        /// <paramref name="start"/>.
        /// </summary>
        private static float[] RowWidths(float[] widths, List<int> order, int start, int count)
        {
            var rowWidths = new float[count];
            for (int k = 0; k < count; k++)
                rowWidths[k] = widths[order[start + k]];

            return rowWidths;
        }

        /// <summary>
        /// Returns the centres, across the pile, of pieces of <paramref name="rowWidths"/> laid side by side and
        /// centred as a row.
        /// </summary>
        private static List<float> SideBySide(float[] rowWidths)
        {
            float total = PileGap * (rowWidths.Length - 1);
            foreach (float width in rowWidths)
                total += width;

            var centers = new List<float>();
            float edge = -total * 0.5f;
            foreach (float width in rowWidths)
            {
                centers.Add(edge + width * 0.5f);
                edge += width + PileGap;
            }

            return centers;
        }

        /// <summary>
        /// Returns the centres of pieces of <paramref name="rowWidths"/> laid in the gaps between the pieces at
        /// <paramref name="below"/>, the middle gaps first, or on top of the only piece below, moved apart until none
        /// of them overlap.
        /// </summary>
        private static List<float> Between(List<float> below, float[] rowWidths)
        {
            var gaps = new List<float>();
            for (int k = 0; k + 1 < below.Count; k++)
                gaps.Add((below[k] + below[k + 1]) * 0.5f);

            if (gaps.Count == 0)
                gaps.Add(below[0]);

            List<float> centers = gaps.GetRange((gaps.Count - rowWidths.Length) / 2, rowWidths.Length);
            MoveApart(centers, rowWidths);
            return centers;
        }

        /// <summary>
        /// Moves the pieces of a row at <paramref name="centers"/> apart, from the middle of the row outwards, until
        /// each one that overlaps its neighbour touches it instead.
        /// </summary>
        private static void MoveApart(List<float> centers, float[] rowWidths)
        {
            int middle = centers.Count / 2;
            int firstLeft = middle - 1;
            if (centers.Count % 2 == 0)
            {
                float overlap = Touching(rowWidths, middle - 1) - (centers[middle] - centers[middle - 1]);
                if (overlap > 0f)
                {
                    centers[middle - 1] -= overlap * 0.5f;
                    centers[middle] += overlap * 0.5f;
                }

                firstLeft = middle - 2;
            }

            for (int k = middle + 1; k < centers.Count; k++)
                centers[k] = Mathf.Max(centers[k], centers[k - 1] + Touching(rowWidths, k - 1));

            for (int k = firstLeft; k >= 0; k--)
                centers[k] = Mathf.Min(centers[k], centers[k + 1] - Touching(rowWidths, k));
        }

        /// <summary>
        /// Returns how far apart the centres of the row's piece at <paramref name="left"/> and the next piece lie when
        /// the two touch.
        /// </summary>
        private static float Touching(float[] rowWidths, int left)
        {
            return (rowWidths[left] + rowWidths[left + 1]) * 0.5f;
        }

        /// <summary>
        /// Measures where <paramref name="item"/> stands on a surface whose up direction is <paramref name="up"/>, with
        /// the floor point where the vertical line through the item's middle first meets its colliders from below.
        /// </summary>
        private static Frame FrameOf(Transform item, Vector3 up)
        {
            Box box;
            bool hasBox = TryGetShapeBox(item, out box) || TryGetBox(item, out box);
            Vector3 along = LongestLevelDirection(item, up, hasBox ? box.Size : Vector3.one);
            Vector3 across = Vector3.Cross(up, along);
            Vector3 center = hasBox ? item.TransformPoint(box.Center) : item.position;
            float height = hasBox ? box.Extent(item, up) : 0f;
            Vector3 bottom = center - up * (height * 0.5f);
            Vector3 floor;
            if (!TryGetLowestCollider(item, bottom, up, height, out floor))
                floor = bottom;

            return new Frame(
                floor,
                along,
                across,
                up,
                hasBox ? box.Extent(item, along) : 0f,
                hasBox ? box.Extent(item, across) : 0f,
                height,
                Vector3.Dot(bottom - floor, up));
        }

        /// <summary>
        /// Gets the box around everything drawn of an object, in its own space with its scale applied. Returns false
        /// when nothing of it is drawn.
        /// </summary>
        private static bool TryGetShapeBox(Transform transform, out Box box)
        {
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            bool found = false;
            foreach (MeshFilter filter in transform.GetComponentsInChildren<MeshFilter>())
            {
                Renderer renderer = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled)
                    continue;

                Bounds bounds = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 local = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                        (corner & 1) == 0 ? -1f : 1f,
                        (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f));
                    Vector3 point = transform.InverseTransformPoint(filter.transform.TransformPoint(local));
                    min = Vector3.Min(min, point);
                    max = Vector3.Max(max, point);
                    found = true;
                }
            }

            if (!found)
            {
                box = default(Box);
                return false;
            }

            Vector3 scaled = Vector3.Scale(max - min, transform.lossyScale);
            var size = new Vector3(Mathf.Abs(scaled.x), Mathf.Abs(scaled.y), Mathf.Abs(scaled.z));
            box = new Box((min + max) * 0.5f, size);
            return true;
        }

        /// <summary>
        /// Gets the lowest point where the vertical line up from <paramref name="bottom"/> meets one of the item's
        /// colliders within <paramref name="height"/>. Returns false when it meets none.
        /// </summary>
        private static bool TryGetLowestCollider(
            Transform item,
            Vector3 bottom,
            Vector3 up,
            float height,
            out Vector3 point)
        {
            const float Margin = 0.05f;
            var ray = new Ray(bottom - up * Margin, up);
            float nearest = float.MaxValue;
            point = bottom;
            foreach (Collider collider in item.GetComponentsInChildren<Collider>())
            {
                RaycastHit hit;
                if (collider.enabled && collider.Raycast(ray, out hit, height + Margin * 2f) && hit.distance < nearest)
                {
                    nearest = hit.distance;
                    point = hit.point;
                }
            }

            return nearest < float.MaxValue;
        }

        /// <summary>
        /// Returns how many pieces of <paramref name="pieceSize"/> fit side by side, <paramref name="gap"/> apart, in
        /// <paramref name="room"/>, and at least one.
        /// </summary>
        private static int Fitting(float room, float pieceSize, float gap)
        {
            if (pieceSize <= 0f)
                return 1;

            return Mathf.Max(1, Mathf.FloorToInt((room + gap) / (pieceSize + gap)));
        }

        /// <summary>
        /// Returns the up direction of the boat <paramref name="item"/> is aboard, or of the world when it is aboard
        /// none.
        /// </summary>
        private static Vector3 SurfaceUp(ShipItem item)
        {
            const float MaxHeel = 45f;
            Transform boat = item.currentActualBoat != null ? item.currentActualBoat.parent : null;
            return boat != null && Vector3.Angle(boat.up, Vector3.up) < MaxHeel ? boat.up : Vector3.up;
        }

        /// <summary>
        /// Returns the level direction, across <paramref name="up"/>, of the item's axis that reaches farthest across
        /// it.
        /// </summary>
        private static Vector3 LongestLevelDirection(Transform item, Vector3 up, Vector3 size)
        {
            Vector3[] directions = { item.right, item.up, item.forward };
            Vector3 best = Vector3.ProjectOnPlane(Vector3.forward, up).normalized;
            float bestReach = 0f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 level = Vector3.ProjectOnPlane(directions[i], up);
                float reach = size[i] * level.magnitude;
                if (level.sqrMagnitude > 0.0001f && reach > bestReach)
                {
                    best = level.normalized;
                    bestReach = reach;
                }
            }

            return best;
        }

        /// <summary>
        /// Lays the pieces out in a row through the cut item's centre, each as far from the next as the widest is wide
        /// plus a small gap, and no lower than the bottom of the cut item.
        /// </summary>
        private void Place()
        {
            Transform template = FirstWithBox();
            Shape shape = ShapeOf(cutItem, template);
            float width = 0f;
            float halfHeight = 0f;
            foreach (Transform piece in pieces)
            {
                Box box;
                if (piece == null || !TryGetBox(piece, out box))
                    continue;

                width = Mathf.Max(width, box.Extent(piece, shape.Axis));
                halfHeight = Mathf.Max(halfHeight, box.Extent(piece, Vector3.up) * 0.5f);
            }

            float spacing = width > 0f ? width + PieceGap : GameSpacing;
            Vector3 rowCenter = shape.Center + Vector3.up * Mathf.Max(0f, halfHeight - shape.HalfHeight);
            for (int i = 0; i < pieces.Count; i++)
            {
                Transform piece = pieces[i];
                if (piece == null)
                    continue;

                Vector3 target = rowCenter + shape.Axis * ((i - (pieces.Count - 1) * 0.5f) * spacing);
                Box box;
                Vector3 pivotToCenter = TryGetBox(piece, out box) ? piece.TransformPoint(box.Center) - piece.position
                    : Vector3.zero;
                piece.position = target - pivotToCenter;
            }
        }

        private Transform FirstWithBox()
        {
            foreach (Transform piece in pieces)
            {
                Box box;
                if (piece != null && TryGetBox(piece, out box))
                    return piece;
            }

            return null;
        }

        /// <summary>
        /// Returns the centre and half height of the item's collider in the world, and the item's axis to lay the row
        /// along.
        /// </summary>
        private static Shape ShapeOf(ShipItem item, Transform template)
        {
            Transform transform = item.transform;
            Box box;
            if (!TryGetBox(transform, out box))
                return new Shape(transform.position, transform.right, 0f);

            Vector3[] directions = { transform.right, transform.up, transform.forward };
            int axis = SpreadAxis(box.Size, directions, PieceLength(template));
            return new Shape(
                transform.TransformPoint(box.Center), directions[axis], box.Extent(transform, Vector3.up) * 0.5f);
        }

        /// <summary>
        /// Returns the index of the item's axis to lay the pieces along: the level axis most across the pieces' long
        /// side, the longer of two equally across, or the longest axis when none is level.
        /// </summary>
        private static int SpreadAxis(Vector3 size, Vector3[] directions, Vector3 pieceLength)
        {
            int longest = 0;
            int best = -1;
            float bestAlong = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (size[i] > size[longest])
                    longest = i;
                if (Mathf.Abs(Vector3.Dot(directions[i], Vector3.up)) >= MaxLevelAxisSlope)
                    continue;

                float along = Mathf.Abs(Vector3.Dot(directions[i], pieceLength.normalized));
                bool clearlyMoreAcross = along < bestAlong - SameDirectionTolerance;
                bool asMuchAcrossAndLonger = best >= 0 && Mathf.Abs(along - bestAlong) <= SameDirectionTolerance
                    && size[i] > size[best];
                if (best < 0 || clearlyMoreAcross || asMuchAcrossAndLonger)
                {
                    best = i;
                    bestAlong = along;
                }
            }

            return best >= 0 ? best : longest;
        }

        /// <summary>
        /// Returns the direction of a piece's longest side in the world, or zero when the piece has no collider.
        /// </summary>
        private static Vector3 PieceLength(Transform piece)
        {
            Box box;
            if (piece == null || !TryGetBox(piece, out box))
                return Vector3.zero;

            Vector3 size = box.Size;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            return axis == 0 ? piece.right : axis == 1 ? piece.up : piece.forward;
        }

        /// <summary>
        /// Gets the box an object's collider fills, in its own space with its scale applied, preferring a box collider,
        /// then a capsule, then a mesh. Returns false when the object has none of them.
        /// </summary>
        private static bool TryGetBox(Transform transform, out Box box)
        {
            Vector3 center;
            Vector3 size;
            var boxCollider = transform.GetComponent<BoxCollider>();
            var capsule = transform.GetComponent<CapsuleCollider>();
            var mesh = transform.GetComponent<MeshCollider>();
            if (boxCollider != null)
            {
                center = boxCollider.center;
                size = boxCollider.size;
            }
            else if (capsule != null)
            {
                center = capsule.center;
                size = Vector3.one * capsule.radius * 2f;
                size[capsule.direction] = Mathf.Max(capsule.height, capsule.radius * 2f);
            }
            else if (mesh != null && mesh.sharedMesh != null)
            {
                center = mesh.sharedMesh.bounds.center;
                size = mesh.sharedMesh.bounds.size;
            }
            else
            {
                box = default(Box);
                return false;
            }

            Vector3 scaled = Vector3.Scale(size, transform.lossyScale);
            box = new Box(center, new Vector3(Mathf.Abs(scaled.x), Mathf.Abs(scaled.y), Mathf.Abs(scaled.z)));
            return true;
        }

        /// <summary>
        /// Where the cut item stood: the floor point under its middle, its directions along and across it and up, its
        /// length, width and height along them, and how far its bottom lies above the floor point.
        /// </summary>
        private struct Frame
        {
            public readonly Vector3 Floor;

            public readonly Vector3 Along;

            public readonly Vector3 Across;

            public readonly Vector3 Up;

            public readonly float Length;

            public readonly float Width;

            public readonly float Height;

            public readonly float Bottom;

            public Frame(
                Vector3 floor,
                Vector3 along,
                Vector3 across,
                Vector3 up,
                float length,
                float width,
                float height,
                float bottom)
            {
                Floor = floor;
                Along = along;
                Across = across;
                Up = up;
                Length = length;
                Width = width;
                Height = height;
                Bottom = bottom;
            }

            /// <summary>
            /// Returns the point <paramref name="along"/>, <paramref name="across"/> and <paramref name="rise"/> away
            /// from the floor point.
            /// </summary>
            public Vector3 At(float along, float across, float rise)
            {
                return Floor + Along * along + Across * across + Up * rise;
            }

            /// <summary>Returns how far <paramref name="point"/> lies above the floor point.</summary>
            public float RiseOf(Vector3 point)
            {
                return Vector3.Dot(point - Floor, Up);
            }
        }

        /// <summary>Where one piece of a pile goes: across and along the pile, and in which layer.</summary>
        private struct Slot
        {
            public readonly int Piece;

            public readonly float Along;

            public readonly float Across;

            public readonly int Layer;

            public Slot(int piece, float along, float across, int layer)
            {
                Piece = piece;
                Along = along;
                Across = across;
                Layer = layer;
            }
        }

        /// <summary>A collider's box: its centre in its object's space and its scaled size.</summary>
        private struct Box
        {
            public readonly Vector3 Center;

            public readonly Vector3 Size;

            public Box(Vector3 center, Vector3 size)
            {
                Center = center;
                Size = size;
            }

            /// <summary>
            /// Returns how far the box reaches along a direction in the world, as its object is turned now.
            /// </summary>
            public float Extent(Transform transform, Vector3 direction)
            {
                return Mathf.Abs(Vector3.Dot(direction, transform.right)) * Size.x
                    + Mathf.Abs(Vector3.Dot(direction, transform.up)) * Size.y
                    + Mathf.Abs(Vector3.Dot(direction, transform.forward)) * Size.z;
            }
        }

        /// <summary>The cut item's centre and half height, and the row's direction.</summary>
        private struct Shape
        {
            public readonly Vector3 Center;

            public readonly Vector3 Axis;

            public readonly float HalfHeight;

            public Shape(Vector3 center, Vector3 axis, float halfHeight)
            {
                Center = center;
                Axis = axis;
                HalfHeight = halfHeight;
            }
        }
    }
}
