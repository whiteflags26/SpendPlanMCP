// Auth0 Configuration
// Using Swagger's callback URL since it's already configured in Auth0
const AUTH0_CONFIG = {
    domain: '',
    clientId: '',
    authorizationParams: {
        redirect_uri: '',
        audience: '',
        scope: 'openid profile email'
    },
    cacheLocation: 'localstorage',
    useRefreshTokens: true
};

// Global variables
let auth0Client = null;
let connection = null;
let isConnected = false;
let accessToken = null;

// DOM elements
const loginScreen = document.getElementById('loginScreen');
const mainApp = document.getElementById('mainApp');
const loginBtn = document.getElementById('loginBtn');
const logoutBtn = document.getElementById('logoutBtn');
const loginError = document.getElementById('loginError');
const userEmail = document.getElementById('userEmail');
const chatMessages = document.getElementById('chatMessages');
const messageInput = document.getElementById('messageInput');
const sendBtn = document.getElementById('sendBtn');
const connectionStatus = document.getElementById('connectionStatus');
const typingIndicator = document.getElementById('typingIndicator');
const clearHistoryBtn = document.getElementById('clearHistoryBtn');
const chatContainer = document.getElementById('chatContainer');

// Initialize the application
async function init() {
    try {
        console.log('Initializing Auth0 client...');
        
        // Initialize Auth0
        auth0Client = await auth0.createAuth0Client(AUTH0_CONFIG);
        
        console.log('Auth0 client initialized');

        // Check if user is authenticated
        const isAuthenticated = await auth0Client.isAuthenticated();
        console.log('Is authenticated:', isAuthenticated);

        if (isAuthenticated) {
            // User is logged in
            console.log('User is authenticated, loading main app...');
            await handleAuthenticated();
        } else {
            // Check for stored callback URL from redirect handler
            const storedCallbackUrl = sessionStorage.getItem('auth_callback_url');
            const authError = sessionStorage.getItem('auth_error');
            
            if (authError) {
                console.error('Auth error from redirect:', authError);
                sessionStorage.removeItem('auth_error');
                showLoginError('Authentication failed: ' + authError);
                showLoginScreen();
            } else if (storedCallbackUrl) {
                try {
                    console.log('Found stored callback URL, processing authentication...');
                    sessionStorage.removeItem('auth_callback_url');
                    
                    // Parse the callback URL to get the query parameters
                    const callbackUrl = new URL(storedCallbackUrl);
                    const code = callbackUrl.searchParams.get('code');
                    const state = callbackUrl.searchParams.get('state');
                    
                    console.log('Code present:', !!code, 'State present:', !!state);
                    
                    if (code && state) {
                        // Temporarily set the URL to include the query params for Auth0 SDK
                        window.history.replaceState({}, document.title, callbackUrl.search);
                        
                        console.log('Handling OAuth redirect callback...');
                        await auth0Client.handleRedirectCallback();
                        console.log('Redirect callback handled successfully');
                        
                        // Clean URL
                        window.history.replaceState({}, document.title, '/');
                        
                        // Now authenticate
                        await handleAuthenticated();
                    } else {
                        console.error('Invalid callback URL - missing code or state');
                        showLoginError('Invalid authentication response');
                        showLoginScreen();
                    }
                } catch (error) {
                    console.error('Error handling stored callback:', error);
                    showLoginError('Authentication failed: ' + (error.message || 'Unknown error'));
                    showLoginScreen();
                }
            } else {
                // Check for redirect callback in current URL
                const query = window.location.search;
                console.log('Query string:', query);
                
                if (query.includes('code=') && query.includes('state=')) {
                    try {
                        console.log('Handling OAuth redirect callback from URL...');
                        await auth0Client.handleRedirectCallback();
                        console.log('Redirect callback handled successfully');
                        
                        // Clean URL
                        window.history.replaceState({}, document.title, '/');
                        
                        // Now authenticate
                        await handleAuthenticated();
                    } catch (error) {
                        console.error('Error handling redirect:', error);
                        showLoginError('Authentication failed: ' + (error.message || 'Unknown error'));
                        showLoginScreen();
                    }
                } else {
                    // Show login screen
                    console.log('No auth callback, showing login screen');
                    showLoginScreen();
                }
            }
        }

        // Setup event listeners
        setupEventListeners();
    } catch (error) {
        console.error('Initialization error:', error);
        showLoginError('Failed to initialize authentication. Please refresh the page.');
        showLoginScreen();
    }
}

// Handle authenticated state
async function handleAuthenticated() {
    try {
        // Get user info
        const user = await auth0Client.getUser();
        
        // Get access token
        accessToken = await auth0Client.getTokenSilently();

        // Update UI
        userEmail.textContent = user.email || user.name || 'User';
        
        // Show main app
        showMainApp();

        // Connect to SignalR
        await connectToHub();
    } catch (error) {
        console.error('Error in authenticated flow:', error);
        showLoginError('Failed to load user session. Please log in again.');
        await logout();
    }
}

// Show login screen
function showLoginScreen() {
    loginScreen.classList.remove('d-none');
    mainApp.classList.add('d-none');
}

// Show main app
function showMainApp() {
    loginScreen.classList.add('d-none');
    mainApp.classList.remove('d-none');
}

// Show login error
function showLoginError(message) {
    loginError.textContent = message;
    loginError.classList.remove('d-none');
}

// Hide login error
function hideLoginError() {
    loginError.classList.add('d-none');
}

// Login handler - using redirect through Swagger's callback URL
async function login() {
    try {
        hideLoginError();
        loginBtn.disabled = true;
        loginBtn.textContent = 'Logging in...';
        
        // Use redirect login (will use Swagger's callback URL)
        await auth0Client.loginWithRedirect({
            authorizationParams: {
                redirect_uri: 'https://localhost:44383/swagger/oauth2-redirect.html',
                audience: 'https://localhost:44383/',
                scope: 'openid profile email'
            }
        });
    } catch (error) {
        console.error('Login error:', error);
        showLoginError('Login failed: ' + (error.error_description || error.message));
        loginBtn.disabled = false;
        loginBtn.innerHTML = '<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" fill="currentColor" class="bi bi-box-arrow-in-right me-2" viewBox="0 0 16 16"><path fill-rule="evenodd" d="M6 3.5a.5.5 0 0 1 .5-.5h8a.5.5 0 0 1 .5.5v9a.5.5 0 0 1-.5.5h-8a.5.5 0 0 1-.5-.5v-2a.5.5 0 0 0-1 0v2A1.5 1.5 0 0 0 6.5 14h8a1.5 1.5 0 0 0 1.5-1.5v-9A1.5 1.5 0 0 0 14.5 2h-8A1.5 1.5 0 0 0 5 3.5v2a.5.5 0 0 0 1 0z"/><path fill-rule="evenodd" d="M11.854 8.354a.5.5 0 0 0 0-.708l-3-3a.5.5 0 1 0-.708.708L10.293 7.5H1.5a.5.5 0 0 0 0 1h8.793l-2.147 2.146a.5.5 0 0 0 .708.708z"/></svg> Log In with Auth0';
    }
}

// Logout handler
async function logout() {
    try {
        // Clear local session and token cache
        // Don't redirect to Auth0 logout since the return URL isn't configured
        
        // Clear Auth0 cache
        const cacheKey = `@@auth0spajs@@::${AUTH0_CONFIG.clientId}::${AUTH0_CONFIG.authorizationParams.audience}::openid profile email`;
        localStorage.removeItem(cacheKey);
        
        // Clear any other Auth0 keys
        Object.keys(localStorage).forEach(key => {
            if (key.startsWith('@@auth0spajs@@')) {
                localStorage.removeItem(key);
            }
        });
        
        // Clear session storage
        sessionStorage.clear();
        
        // Disconnect SignalR if connected
        if (connection) {
            try {
                await connection.stop();
            } catch (e) {
                console.log('Error stopping connection:', e);
            }
        }
        
        // Reset state
        connection = null;
        isConnected = false;
        accessToken = null;
        
        // Reload the page to show login screen
        window.location.href = '/';
    } catch (error) {
        console.error('Logout error:', error);
        // Force reload anyway
        window.location.href = '/';
    }
}

// Setup event listeners
function setupEventListeners() {
    loginBtn.addEventListener('click', login);
    logoutBtn.addEventListener('click', logout);
    
    sendBtn.addEventListener('click', sendMessage);
    
    messageInput.addEventListener('input', () => {
        sendBtn.disabled = !messageInput.value.trim();
        autoResize(messageInput);
    });
    
    messageInput.addEventListener('keydown', (e) => {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    });

    clearHistoryBtn.addEventListener('click', clearHistory);
}

// Auto-resize textarea
function autoResize(textarea) {
    textarea.style.height = 'auto';
    textarea.style.height = Math.min(textarea.scrollHeight, 120) + 'px';
}

// Connect to SignalR hub
async function connectToHub() {
    try {
        updateConnectionStatus('connecting');
        
        if (!accessToken) {
            throw new Error('No access token available');
        }

        connection = new signalR.HubConnectionBuilder()
            .withUrl('/chathub', {
                accessTokenFactory: () => accessToken
            })
            .withAutomaticReconnect()
            .configureLogging(signalR.LogLevel.Information)
            .build();

        // Handle incoming messages
        connection.on('ReceiveMessage', (sender, message, isError = false) => {
            addMessage(sender, message, isError);
        });

        // Handle typing indicator
        connection.on('Typing', (isTyping) => {
            if (isTyping) {
                typingIndicator.classList.remove('d-none');
                typingIndicator.classList.add('d-flex');
            } else {
                typingIndicator.classList.remove('d-flex');
                typingIndicator.classList.add('d-none');
            }
            if (isTyping) {
                scrollToBottom();
            }
        });

        // Handle reconnection
        connection.onreconnecting(() => {
            updateConnectionStatus('connecting');
            addSystemMessage('Connection lost. Reconnecting...');
        });

        connection.onreconnected(() => {
            updateConnectionStatus('connected');
            addSystemMessage('Reconnected successfully!');
        });

        connection.onclose(() => {
            updateConnectionStatus('disconnected');
            addSystemMessage('Connection closed. Please refresh the page.');
        });

        await connection.start();
        updateConnectionStatus('connected');
        isConnected = true;
        
    } catch (error) {
        console.error('Connection failed:', error);
        updateConnectionStatus('disconnected');
        addSystemMessage('Failed to connect to server. Please refresh the page.');
    }
}

// Update connection status indicator
function updateConnectionStatus(status) {
    connectionStatus.className = 'badge';
    
    if (status === 'connected') {
        connectionStatus.classList.add('bg-success');
        connectionStatus.textContent = 'Connected';
    } else if (status === 'connecting') {
        connectionStatus.classList.add('bg-warning');
        connectionStatus.textContent = 'Connecting...';
    } else {
        connectionStatus.classList.add('bg-secondary');
        connectionStatus.textContent = 'Disconnected';
    }
}

// Send message to server
async function sendMessage() {
    const message = messageInput.value.trim();
    
    if (!message || !isConnected) {
        return;
    }

    // Clear input immediately
    messageInput.value = '';
    messageInput.style.height = 'auto';
    sendBtn.disabled = true;

    try {
        await connection.invoke('SendMessage', message);
    } catch (error) {
        console.error('Error sending message:', error);
        addSystemMessage('Failed to send message. Please try again.', true);
    }
}

// Add message to chat
function addMessage(sender, content, isError = false) {
    const messageDiv = document.createElement('div');
    messageDiv.className = `message ${sender.toLowerCase()}`;
    
    if (isError) {
        messageDiv.classList.add('error');
    }

    // Avatar with SVG icon
    const avatar = document.createElement('div');
    avatar.className = 'avatar-icon';
    
    // Select appropriate SVG icon
    let svgIcon = '';
    const senderLower = sender.toLowerCase();
    
    if (senderLower === 'user') {
        // Person icon
        svgIcon = `<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" fill="currentColor" viewBox="0 0 16 16">
            <path d="M8 8a3 3 0 1 0 0-6 3 3 0 0 0 0 6m2-3a2 2 0 1 1-4 0 2 2 0 0 1 4 0m4 8c0 1-1 1-1 1H3s-1 0-1-1 1-4 6-4 6 3 6 4m-1-.004c-.001-.246-.154-.986-.832-1.664C11.516 10.68 10.289 10 8 10s-3.516.68-4.168 1.332c-.678.678-.83 1.418-.832 1.664z"/>
        </svg>`;
    } else if (senderLower === 'assistant') {
        // Robot icon
        svgIcon = `<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" fill="currentColor" viewBox="0 0 16 16">
            <path d="M6 12.5a.5.5 0 0 1 .5-.5h3a.5.5 0 0 1 0 1h-3a.5.5 0 0 1-.5-.5M3 8.062C3 6.76 4.235 5.765 5.53 5.886a26.6 26.6 0 0 0 4.94 0C11.765 5.765 13 6.76 13 8.062v1.157a.93.93 0 0 1-.765.935c-.845.147-2.34.346-4.235.346s-3.39-.2-4.235-.346A.93.93 0 0 1 3 9.219zm4.542-.827a.25.25 0 0 0-.217.068l-.92.9a25 25 0 0 1-1.871-.183.25.25 0 0 0-.068.495c.55.076 1.232.149 2.02.193a.25.25 0 0 0 .189-.071l.754-.736.847 1.71a.25.25 0 0 0 .404.062l.932-.97a25 25 0 0 0 1.922-.188.25.25 0 0 0-.068-.495c-.538.074-1.207.145-1.98.189a.25.25 0 0 0-.166.076l-.754.785-.842-1.7a.25.25 0 0 0-.182-.135"/>
            <path d="M8.5 1.866a1 1 0 1 0-1 0V3h-2A4.5 4.5 0 0 0 1 7.5V8a1 1 0 0 0-1 1v2a1 1 0 0 0 1 1v1a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-1a1 1 0 0 0 1-1V9a1 1 0 0 0-1-1v-.5A4.5 4.5 0 0 0 10.5 3h-2zM14 7.5V13a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1V7.5A3.5 3.5 0 0 1 5.5 4h5A3.5 3.5 0 0 1 14 7.5"/>
        </svg>`;
    } else {
        // System messages - no icon
        svgIcon = '';
    }
    
    avatar.innerHTML = svgIcon;

    // Message bubble
    const bubble = document.createElement('div');
    bubble.className = 'message-bubble';
    bubble.innerHTML = formatMessage(content);

    messageDiv.appendChild(avatar);
    messageDiv.appendChild(bubble);
    
    chatMessages.appendChild(messageDiv);
    scrollToBottom();
}

// Format message content
function formatMessage(text) {
    // Escape HTML
    text = text.replace(/&/g, '&amp;')
               .replace(/</g, '&lt;')
               .replace(/>/g, '&gt;');
    
    // Replace bold **text**
    text = text.replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>');
    
    // Replace code `text`
    text = text.replace(/`(.*?)`/g, '<code>$1</code>');
    
    // Replace newlines with <br>
    text = text.replace(/\n/g, '<br>');
    
    return text;
}

// Add system message
function addSystemMessage(message, isError = false) {
    addMessage('system', message, isError);
}

// Clear conversation history
async function clearHistory() {
    if (!isConnected) {
        return;
    }

    try {
        await connection.invoke('ClearHistory');
        chatMessages.innerHTML = '';
        addSystemMessage('Conversation cleared');
    } catch (error) {
        console.error('Error clearing history:', error);
        addSystemMessage('Failed to clear history. Please try again.', true);
    }
}

// Scroll to bottom of chat
function scrollToBottom() {
    setTimeout(() => {
        chatContainer.scrollTop = chatContainer.scrollHeight;
    }, 100);
}

// Initialize when DOM is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}
