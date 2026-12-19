using Cavern.Format.Utilities;

namespace CavernPipeServer.Logic;

/// <summary>
/// Adapts the queued pipe input to the forward-only position operations used while parsing stream headers.
/// </summary>
public sealed class PipeInputStream : QueueStream {
    /// <summary>
    /// Position in bytes from the start of the incoming stream.
    /// </summary>
    long position;

    /// <summary>
    /// The first bytes of the stream, used to identify a WAVE header.
    /// </summary>
    readonly byte[] syncWord = new byte[4];

    /// <summary>
    /// Number of initial bytes already inspected.
    /// </summary>
    int syncWordBytesRead;

    /// <summary>
    /// Whether the incoming stream has a WAVE header.
    /// </summary>
    bool isWave;

    /// <inheritdoc/>
    public override long Length => isWave ? position + base.Length : base.Length;

    /// <inheritdoc/>
    public override long Position {
        get => position;
        set {
            if (value < position) {
                throw new NotSupportedException();
            }
            byte[] skipBuffer = new byte[4096];
            while (position < value) {
                int toRead = (int)Math.Min(skipBuffer.Length, value - position);
                if (Read(skipBuffer, 0, toRead) == 0) {
                    throw new EndOfStreamException();
                }
            }
        }
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) {
        int read = base.Read(buffer, offset, count);
        if (syncWordBytesRead < syncWord.Length) {
            int bytesToInspect = Math.Min(syncWord.Length - syncWordBytesRead, read);
            Array.Copy(buffer, offset, syncWord, syncWordBytesRead, bytesToInspect);
            syncWordBytesRead += bytesToInspect;
            if (syncWordBytesRead == syncWord.Length) {
                isWave = syncWord[0] == 'R' &&
                    ((syncWord[1] == 'I' && syncWord[2] == 'F' && syncWord[3] == 'F') || (syncWord[1] == 'F' && syncWord[2] == '6' && syncWord[3] == '4'));
            }
        }
        position += read;
        return read;
    }
}
