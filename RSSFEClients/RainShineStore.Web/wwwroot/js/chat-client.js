// RainShineStore WebRTC chat client.
// Establishes a SignalR connection to Chat.Api for signaling + fallback text
// relay, and a peer-to-peer RTCPeerConnection data channel using Coturn
// (STUN/TURN) for NAT traversal so messages can flow directly between peers
// once connected.
//
// Usage from Blazor (via IJSRuntime):
//   const chat = await import('./js/chat-client.js');
//   const handle = await chat.connect(hubUrl, conversationId, iceServers, dotNetRef);
//   chat.send(handle, "hello");
//   chat.disconnect(handle);
//
// dotNetRef must expose these invokable methods:
//   OnMessageReceived(senderUserId, body, sentAtUtc, deliveredPeerToPeer)
//   OnPeerJoined(userId) / OnPeerLeft(userId)
//   OnConnectionStateChanged(state)  // "connecting" | "connected" | "disconnected"

export async function connect(hubUrl, conversationId, iceServers, dotNetRef) {
    const connection = new signalR.HubConnectionBuilder()
        .withUrl(hubUrl, { accessTokenFactory: () => dotNetRef.invokeMethodAsync('GetAccessToken') })
        .withAutomaticReconnect()
        .build();

    const state = {
        connection,
        conversationId,
        dotNetRef,
        peerConnection: null,
        dataChannel: null,
        iceServers,
    };

    connection.on('ReceiveSignal', async (convId, fromUserId, type, payloadJson) => {
        if (convId !== conversationId) return;
        await handleSignal(state, type, JSON.parse(payloadJson));
    });

    connection.on('ReceiveMessage', (convId, messageId, senderUserId, body, sentAtUtc) => {
        if (convId !== conversationId) return;
        dotNetRef.invokeMethodAsync('OnMessageReceived', senderUserId, body, sentAtUtc, false);
    });

    connection.on('PeerJoined', (convId, userId) => {
        if (convId !== conversationId) return;
        dotNetRef.invokeMethodAsync('OnPeerJoined', userId);
        // The peer who was already in the room initiates the WebRTC offer.
        createPeerConnection(state, /* isInitiator */ true);
    });

    connection.on('PeerLeft', (convId, userId) => {
        if (convId !== conversationId) return;
        dotNetRef.invokeMethodAsync('OnPeerLeft', userId);
        teardownPeerConnection(state);
    });

    await connection.start();
    await connection.invoke('JoinConversation', conversationId);
    dotNetRef.invokeMethodAsync('OnConnectionStateChanged', 'connected');

    return state;
}

function createPeerConnection(state, isInitiator) {
    if (state.peerConnection) return;

    const pc = new RTCPeerConnection({ iceServers: state.iceServers });
    state.peerConnection = pc;

    pc.onicecandidate = (event) => {
        if (event.candidate) {
            sendSignal(state, 'ice-candidate', event.candidate);
        }
    };

    pc.ondatachannel = (event) => {
        setupDataChannel(state, event.channel);
    };

    if (isInitiator) {
        const channel = pc.createDataChannel('chat');
        setupDataChannel(state, channel);

        pc.createOffer()
            .then((offer) => pc.setLocalDescription(offer))
            .then(() => sendSignal(state, 'offer', pc.localDescription));
    }
}

function setupDataChannel(state, channel) {
    state.dataChannel = channel;
    channel.onmessage = (event) => {
        const payload = JSON.parse(event.data);
        state.dotNetRef.invokeMethodAsync('OnMessageReceived', payload.senderUserId, payload.body, payload.sentAtUtc, true);
    };
    channel.onopen = () => state.dotNetRef.invokeMethodAsync('OnConnectionStateChanged', 'p2p-connected');
    channel.onclose = () => state.dotNetRef.invokeMethodAsync('OnConnectionStateChanged', 'p2p-disconnected');
}

async function handleSignal(state, type, payload) {
    if (type === 'offer') {
        createPeerConnection(state, false);
        await state.peerConnection.setRemoteDescription(payload);
        const answer = await state.peerConnection.createAnswer();
        await state.peerConnection.setLocalDescription(answer);
        sendSignal(state, 'answer', state.peerConnection.localDescription);
    } else if (type === 'answer') {
        await state.peerConnection.setRemoteDescription(payload);
    } else if (type === 'ice-candidate') {
        if (state.peerConnection) {
            await state.peerConnection.addIceCandidate(payload);
        }
    }
}

function sendSignal(state, type, payload) {
    state.connection.invoke('SendSignal', state.conversationId, type, JSON.stringify(payload));
}

function teardownPeerConnection(state) {
    state.dataChannel?.close();
    state.peerConnection?.close();
    state.dataChannel = null;
    state.peerConnection = null;
}

export function send(state, body, senderUserId) {
    // Prefer the direct P2P data channel; fall back to the server relay (which
    // also persists the message for history) if the channel isn't open yet.
    if (state.dataChannel && state.dataChannel.readyState === 'open') {
        state.dataChannel.send(JSON.stringify({ senderUserId, body, sentAtUtc: new Date().toISOString() }));
        state.connection.invoke('SendMessage', state.conversationId, body, true);
    } else {
        state.connection.invoke('SendMessage', state.conversationId, body, false);
    }
}

export async function disconnect(state) {
    teardownPeerConnection(state);
    await state.connection.invoke('LeaveConversation', state.conversationId).catch(() => {});
    await state.connection.stop();
}
