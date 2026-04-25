using System;
using System.IO;
using System.IO.Compression;
using Protobuf;

namespace THUAI9.Unity.Playback
{
    /// <summary>
    /// THUAI9 回放文件读取器。
    /// 当前文件格式与 logic 侧保持一致：
    /// - 文件头：PB + 版本 + 保留字节
    /// - uint32 teamCount
    /// - uint32 playerCount
    /// - 后续整体为 GZip 数据块
    /// - 解压后依次为：消息数、每条消息偏移、消息长度、protobuf 消息体
    /// </summary>
    public class MessageReader
    {
        private BinaryReader reader;
        private long[] messageOffsets;
        private int currentMsgIndex = -1;
        private MemoryStream memoryStream;
        private bool disposed;

        public uint TeamCount { get; private set; }
        public uint PlayerCount { get; private set; }

        public void LoadData(byte[] data)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(MessageReader));
            }

            reader?.Close();
            memoryStream?.Dispose();
            reader = null;
            memoryStream = null;
            messageOffsets = null;
            currentMsgIndex = -1;

            using (var headerStream = new MemoryStream(data))
            using (var headerReader = new BinaryReader(headerStream))
            {
                byte magic1 = headerReader.ReadByte();
                byte magic2 = headerReader.ReadByte();
                if (magic1 != 'P' || magic2 != 'B')
                {
                    throw new FormatException($"回放文件头非法：期望 PB，实际为 {(char)magic1}{(char)magic2}");
                }

                byte version = headerReader.ReadByte();
                _ = headerReader.ReadByte();
                TeamCount = headerReader.ReadUInt32();
                PlayerCount = headerReader.ReadUInt32();

                if (version != PlayBackConstant.FILE_VERSION)
                {
                    throw new FormatException($"回放版本不匹配：当前文件版本 {version}，期望版本 {PlayBackConstant.FILE_VERSION}");
                }
            }

            const int headerSize = 12;
            byte[] compressedData = new byte[data.Length - headerSize];
            Array.Copy(data, headerSize, compressedData, 0, compressedData.Length);

            using (var compressedStream = new MemoryStream(compressedData))
            using (var gzipStream = new GZipStream(compressedStream, CompressionMode.Decompress))
            {
                memoryStream = new MemoryStream();
                gzipStream.CopyTo(memoryStream);
                memoryStream.Position = 0;

                reader = new BinaryReader(memoryStream);
                int messageCount = reader.ReadInt32();
                if (messageCount < 0 || messageCount > PlayBackConstant.MAX_MESSAGE_COUNT)
                {
                    throw new FormatException($"回放消息数量非法：{messageCount}");
                }

                messageOffsets = new long[messageCount];
                for (int i = 0; i < messageCount; i++)
                {
                    messageOffsets[i] = reader.ReadInt64();
                }

                Reset();
            }
        }

        public void Reset()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(MessageReader));
            }

            currentMsgIndex = -1;
            if (memoryStream != null)
            {
                memoryStream.Position = 0;
            }
        }

        public void StartPlay()
        {
            Reset();
        }

        public MessageToClient ReadNextMessage()
        {
            if (disposed || messageOffsets == null || currentMsgIndex >= messageOffsets.Length - 1)
            {
                return null;
            }

            currentMsgIndex++;
            memoryStream.Position = messageOffsets[currentMsgIndex];

            int messageLength = reader.ReadInt32();
            byte[] messageData = reader.ReadBytes(messageLength);
            return MessageToClient.Parser.ParseFrom(messageData);
        }

        public MessageToClient ReadMessageAt(int index)
        {
            if (disposed || messageOffsets == null || index < 0 || index >= messageOffsets.Length)
            {
                return null;
            }

            memoryStream.Position = messageOffsets[index];
            int messageLength = reader.ReadInt32();
            byte[] messageData = reader.ReadBytes(messageLength);
            return MessageToClient.Parser.ParseFrom(messageData);
        }

        public int GetMessageCount()
        {
            return messageOffsets?.Length ?? 0;
        }

        public int GetCurrentIndex()
        {
            return currentMsgIndex;
        }

        public void Seek(int index)
        {
            if (messageOffsets != null && index >= 0 && index < messageOffsets.Length)
            {
                currentMsgIndex = index - 1;
            }
        }

        public bool IsAtEnd()
        {
            return messageOffsets == null || currentMsgIndex >= messageOffsets.Length - 1;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            reader?.Close();
            memoryStream?.Dispose();
            reader = null;
            memoryStream = null;
            messageOffsets = null;
            disposed = true;
        }
    }
}
