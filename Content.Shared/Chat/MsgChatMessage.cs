using Content.Shared._Oblivion.Chat; // Oblivion
using System.IO;
using JetBrains.Annotations;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared.Chat
{
    [Serializable, NetSerializable]
    public sealed class ChatMessage
    {
        public ChatChannel Channel;

        /// <summary>
        /// This is the text spoken by the entity, after accents and such were applied.
        /// This should have <see cref="FormattedMessage.EscapeText"/> applied before using it in any rich text box.
        /// </summary>
        public string Message;

        /// <summary>
        /// This is the <see cref="Message"/> but with special characters escaped and wrapped in some rich text
        /// formatting tags.
        /// </summary>
        public string WrappedMessage;

        public NetEntity SenderEntity;

        /// <summary>
        ///     Identifier sent when <see cref="SenderEntity"/> is <see cref="NetEntity.Invalid"/>
        ///     if this was sent by a player to assign a key to the sender of this message.
        ///     This is unique per sender.
        /// </summary>
        public int? SenderKey;

        public bool HideChat;
        public Color? MessageColorOverride;
        public string? AudioPath;
        public float AudioVolume;
        public bool CanCoalesce; // Goobstation Edit
        public bool HidePopup; // Trauma phones

        // <Whiskey> - CMSS runechat
        /// <summary>
        /// Optional client-side visual style for the overhead speech bubble.
        /// This does not change how the message is rendered in the chat window.
        /// </summary>
        public string? SpeechStyleClass;
        // </Whiskey>

        /// <summary>
        /// Oblivion - chaves do emote, para o cliente mostrar a ação no idioma do jogador.
        /// </summary>
        public LocalizedEmote? LocalizedEmote;

        [NonSerialized]
        public bool Read;

        // Goobstation Edit - Coalescing Chat, Trauma added HidePopup
        public ChatMessage(ChatChannel channel, string message, string wrappedMessage, NetEntity source, int? senderKey, bool hideChat = false, Color? colorOverride = null, string? audioPath = null, float audioVolume = 0, bool canCoalesce = true, bool hidePopup = false, string? speechStyleClass = null) // Whiskey - CMSS runechat
        {
            Channel = channel;
            Message = message;
            WrappedMessage = wrappedMessage;
            SenderEntity = source;
            SenderKey = senderKey;
            HideChat = hideChat;
            MessageColorOverride = colorOverride;
            AudioPath = audioPath;
            AudioVolume = audioVolume;
            CanCoalesce = canCoalesce; // Goobstation Edit
            HidePopup = hidePopup; // Trauma phones
            SpeechStyleClass = speechStyleClass; // Whiskey - CMSS runechat
        }

        public ChatMessage(ChatMessage copyFrom)
        {
            Channel = copyFrom.Channel;
            Message = copyFrom.Message;
            WrappedMessage = copyFrom.WrappedMessage;
            SenderEntity = copyFrom.SenderEntity;
            SenderKey = copyFrom.SenderKey;
            HideChat = copyFrom.HideChat;
            MessageColorOverride = copyFrom.MessageColorOverride;
            AudioPath = copyFrom.AudioPath;
            AudioVolume = copyFrom.AudioVolume;
            CanCoalesce = copyFrom.CanCoalesce;
            HidePopup = copyFrom.HidePopup;
            SpeechStyleClass = copyFrom.SpeechStyleClass; // Whiskey - CMSS runechat
            LocalizedEmote = copyFrom.LocalizedEmote; // Oblivion
            Read = copyFrom.Read;
        }
    }

    /// <summary>
    ///     Sent from server to client to notify the client about a new chat message.
    /// </summary>
    [UsedImplicitly]
    public sealed class MsgChatMessage : NetMessage
    {
        public override MsgGroups MsgGroup => MsgGroups.Command;

        public ChatMessage Message = default!;

        public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
        {
            var length = buffer.ReadVariableInt32();
            buffer.AssertAtLeastSize(length);
            using var stream = new MemoryStream(length);
            buffer.ReadAlignedMemory(stream, length);
            serializer.DeserializeDirect(stream, out Message);
        }

        public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
        {
            var stream = new MemoryStream();
            serializer.SerializeDirect(stream, Message);
            buffer.WriteVariableInt32((int) stream.Length);
            buffer.Write(stream.AsSpan());
        }
    }
}
