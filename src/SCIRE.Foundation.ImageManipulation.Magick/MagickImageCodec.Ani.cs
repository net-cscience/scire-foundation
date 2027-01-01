using System.Buffers.Binary;

namespace SCIRE.Foundation.ImageManipulation.Magick;

// Microsoft, Multimedia Data Standards Update (1994), pp. 9–10, Windows NT Animated Cursor RIFF Files.
// https://www.mmsp.ece.mcgill.ca/Documents/AudioFormats/WAVE/Docs/RIFFNEW.pdf#page=9
public sealed partial class MagickImageCodec
{
    private static CodecCapabilities AniCapabilities()
    {
        bool read = Coder(ImageFormat.Cur)?.SupportsReading == true && Coder(ImageFormat.Ico)?.SupportsReading == true;
        bool write = Coder(ImageFormat.Cur)?.SupportsWriting == true;
        return new CodecCapabilities(read, write, read || write);
    }

    private SequenceResult DecodeAni(ReadOnlySpan<byte> bytes, DecodeLimits limits)
    {
        if (bytes.Length < 12 || !bytes.StartsWith("RIFF"u8) || !bytes[8..].StartsWith("ACON"u8)
            || U32(bytes, 4) != bytes.Length - 8)
            return Invalid("Invalid RIFF ACON container.");

        ReadOnlySpan<byte> header = default, rates = default, order = default, icons = default;
        var chunks = bytes[12..];
        while (!chunks.IsEmpty)
        {
            if (!TryChunk(chunks, out var chunk, out var consumed))
                return Invalid("Truncated ANI chunk or missing padding.");
            chunks = chunks[consumed..];
            var data = chunk[8..];
            if (chunk.StartsWith("anih"u8))
            {
                if (!header.IsEmpty || data.Length != 36 || U32(data, 0) != 36 || (U32(data, 32) & 1) == 0)
                    return Invalid("Expected a single 36-byte icon animation header.");
                header = data;
            }
            else if (chunk.StartsWith("rate"u8) || chunk.StartsWith("seq "u8))
            {
                bool timing = chunk.StartsWith("rate"u8);
                if (header.IsEmpty || data.IsEmpty || data.Length != 4L * U32(header, 8)
                    || !(timing ? rates : order).IsEmpty)
                    return Invalid("Invalid ANI step table.");
                if (timing)
                    rates = data;
                else
                    order = data;
            }
            else if (chunk.StartsWith("LIST"u8))
            {
                if (data.Length < 4)
                    return Invalid("Missing ANI list type.");
                if (!data.StartsWith("fram"u8))
                    continue;
                if (header.IsEmpty || !icons.IsEmpty || data.Length == 4)
                    return Invalid("Invalid ANI frame list.");
                icons = data[4..];
            }
        }

        if (header.IsEmpty || icons.IsEmpty)
            return Invalid("Missing ANI header or frames.");
        uint stored = U32(header, 4), steps = U32(header, 8);
        if (stored > limits.MaxFrames || steps > limits.MaxFrames)
            return new ImageReadError(ImageReadErrorKind.FrameLimitExceeded, "ANI frame or step count exceeds the limit.");
        if (stored == 0 || steps == 0 || (order.IsEmpty && (stored != steps || (U32(header, 32) & 2) != 0)))
            return Invalid("Invalid ANI frame or step count.");

        var sources = new List<Image<Rgba32>>();
        int remaining = limits.MaxPixels;
        while (!icons.IsEmpty)
        {
            if (!TryChunk(icons, out var chunk, out var consumed))
                return Invalid("Truncated ANI frame.");
            icons = icons[consumed..];
            if (!chunk.StartsWith("icon"u8))
                continue;
            var payload = chunk[8..];
            if (sources.Count >= stored || !ValidDirectory(payload))
                return Invalid("Invalid ANI icon directory.");
            if (remaining == 0)
                return TooLarge();

            var format = payload[2] == 2 ? ImageFormat.Cur : ImageFormat.Ico;
            var result = Decode(payload, format, new DecodeLimits(remaining, limits.MaxFrames));
            if (result is ImageReadError error)
                return error;
            if (result is not ImageSequence<Rgba32> group)
                return Invalid("Missing ANI icon.");
            // Multiple resolutions belong to one step. Charge all decoded pixels and keep the largest raster.
            foreach (var frame in group.Frames)
                remaining -= frame.Image.Width * frame.Image.Height;
            sources.Add(group.Frames.MaxBy(f => f.Image.Width * f.Image.Height)!.Image);
        }
        if (sources.Count != stored)
            return Invalid("ANI frame count does not match its header.");

        var frames = new List<ImageFrame<Rgba32>>();
        remaining = limits.MaxPixels;
        for (int step = 0; step < steps; step++)
        {
            uint index = order.IsEmpty ? (uint)step : U32(order, step * 4);
            if (index >= stored)
                return Invalid("ANI step references a missing icon.");
            var image = sources[(int)index];
            remaining -= image.Width * image.Height;
            if (remaining < 0)
                return TooLarge();
            uint jiffies = rates.IsEmpty ? U32(header, 28) : U32(rates, step * 4);
            var duration = TimeSpan.FromTicks((jiffies * TimeSpan.TicksPerSecond + 30) / 60);
            frames.Add(new ImageFrame<Rgba32>(image, duration));
        }
        return new ImageSequence<Rgba32>(frames);
    }

    private static uint U32(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(bytes[offset..]);

    private static bool TryChunk(ReadOnlySpan<byte> bytes, out ReadOnlySpan<byte> chunk, out int consumed)
    {
        chunk = default;
        consumed = 0;
        if (bytes.Length < 8)
            return false;
        var length = U32(bytes, 4);
        long paddedSize = 8L + length + (length & 1);
        if (paddedSize > bytes.Length)
            return false;
        chunk = bytes[..(8 + (int)length)];
        consumed = (int)paddedSize;
        return true;
    }

    private static bool ValidDirectory(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 6 || U32(bytes, 0) is not (0x10000 or 0x20000))
            return false;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes[4..]);
        int end = 6 + 16 * count;
        if (count == 0 || end > bytes.Length)
            return false;
        for (int offset = 6; offset < end; offset += 16)
        {
            uint size = U32(bytes, offset + 8), start = U32(bytes, offset + 12);
            if (size == 0 || start < end || (long)start + size > bytes.Length)
                return false;
        }
        return true;
    }

    // ImageMagick's shared ICO/CUR writer produces an ICO directory. CUR stores hotspots instead
    // of planes and bit depth. The raster-only contract uses the top-left pixel as the hotspot.
    private static void SetCursorDirectory(byte[] bytes)
    {
        if (!ValidDirectory(bytes))
            throw new InvalidDataException("Invalid cursor directory produced by the native writer.");
        bytes[2] = 2;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(4));
        for (int i = 0; i < count; i++)
            bytes.AsSpan(10 + 16 * i, 4).Clear();
    }

    private byte[] EncodeAni(ImageSequence<Rgba32> sequence)
    {
        if (sequence.RepeatCount != 0)
            throw new NotSupportedException("ANI has no finite loop count.");
        var frames = sequence.Frames;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(0);
        writer.Write("ACONanih"u8);
        writer.Write(36);
        writer.Write(36);
        writer.Write(frames.Count);
        writer.Write(frames.Count);
        writer.Write(new byte[16]); // Reserved size, depth and planes.
        writer.Write(Jiffies(frames[0].Duration));
        writer.Write(1); // AF_ICON. Store steps in display order.
        writer.Write("rate"u8);
        writer.Write(checked(4 * frames.Count));
        foreach (var frame in frames)
            writer.Write(Jiffies(frame.Duration));

        writer.Write("LIST"u8);
        long listSizeOffset = stream.Position;
        writer.Write(0);
        writer.Write("fram"u8);
        foreach (var frame in frames)
        {
            if (frame.Image.Width > 256 || frame.Image.Height > 256)
                throw new ArgumentOutOfRangeException(nameof(sequence), "ANI cursor frames cannot exceed 256 × 256.");
            var cursor = Encode(new ImageSequence<Rgba32>([frame]), ImageFormat.Cur);
            writer.Write("icon"u8);
            writer.Write(cursor.Length);
            writer.Write(cursor);
            if ((cursor.Length & 1) != 0)
                writer.Write((byte)0);
        }
        stream.Position = listSizeOffset;
        writer.Write(checked((uint)(stream.Length - listSizeOffset - 4)));
        stream.Position = 4;
        writer.Write(checked((uint)(stream.Length - 8)));
        return stream.ToArray();
    }

    private static uint Jiffies(TimeSpan duration) =>
        checked((uint)Math.Max(1, Math.Round(duration.TotalSeconds * 60, MidpointRounding.AwayFromZero)));
}
