using System;
using System.Collections.Generic;
using System.Linq;
using Dialogue;
using UnityEngine;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;

namespace Phone.Messages
{
    [RequireComponent(typeof(UIDocument))]
    public class PhoneMessagesUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MessageManager messageManager;
        [SerializeField] private VisualTreeAsset contactRowTemplate;
        [SerializeField] private VisualTreeAsset messageBubbleTemplate;
        [SerializeField] private PhoneDialogueController phoneDialogueController;
        
        private VisualElement _messagesScreen;
        private VisualElement _replyArea;
        
        private Label _headerTitle;
        private Label _homeUnreadBadge;

        private ScrollView _contactsList;
        private ScrollView _conversationList;
        private ScrollView _replyList;

        private PhoneContact _currentContact;
        
        private bool _isMessagesOpen;

        #region Lifecycle

            private void OnEnable()
            {
                if (!TryAssignReferences())
                {
                    enabled = false;
                    return;
                }

                SubscribeEvents();

                UpdateHomeUnreadBadge();
                
                _messagesScreen.style.display = DisplayStyle.None;
            }
            
            private void OnDisable()
            {
                UnSubscribeEvents();
            }

        #endregion

        #region Initialization

            private bool TryAssignReferences()
            {
                AssignUIElements();
                
                if (messageManager == null ||
                    contactRowTemplate == null ||
                    messageBubbleTemplate == null ||
                    _messagesScreen == null ||
                    _headerTitle == null ||
                    _contactsList == null ||
                    _conversationList == null ||
                    _homeUnreadBadge == null ||
                    _replyArea == null ||
                    _replyList == null ||
                    phoneDialogueController == null)
                {
                    Debug.LogError("Phone Messages UI has missing references or UI elements.", this);
                    return false;
                }
                
                return true;
            }
            
            private void AssignUIElements()
            {
                var root = GetComponent<UIDocument>().rootVisualElement;
                
                _messagesScreen = root.Q<VisualElement>("MessagesScreen");
                _replyArea = root.Q<VisualElement>("ReplyArea");
                
                _headerTitle = root.Q<Label>("MessagesHeaderTitle");

                _contactsList = root.Q<ScrollView>("ContactsList");
                _conversationList = root.Q<ScrollView>("ConversationList");
                _replyList = root.Q<ScrollView>("ReplyList");
                
                _homeUnreadBadge = root.Q<Label>("HomeUnreadBadge");
            }
            
            private void SubscribeEvents()
            {
                if (messageManager != null)
                {
                    messageManager.ConversationChanged += OnConversationChanged;
                }

                if (phoneDialogueController != null)
                {
                    phoneDialogueController.RepliesChanged += OnRepliesChanged;
                }
            }

            private void UnSubscribeEvents()
            {
                if (messageManager != null)
                {
                    messageManager.ConversationChanged -= OnConversationChanged;
                }
            
                if (phoneDialogueController != null)
                {
                    phoneDialogueController.RepliesChanged -= OnRepliesChanged;
                }
            }

        #endregion

        #region Navigation

        public void OpenMessages()
        {
            _isMessagesOpen = true;
            
            _messagesScreen.style.display = DisplayStyle.Flex;

            ShowContacts();
        }
        
        public void CloseMessages()
        {
            _isMessagesOpen = false;
            _currentContact = null;

            HideReplyOptions();

            _messagesScreen.style.display = DisplayStyle.None;
        }
        
        public bool TryGoBack()
        {
            if (_currentContact == null) return false;
            
            ShowContacts();
            return true;
        }

        #endregion

        #region Contacts

            private void ShowContacts()
            {
                HideReplyOptions();
                
                _currentContact = null;
                _headerTitle.text = "Messages";
                
                _contactsList.style.display = DisplayStyle.Flex;
                _conversationList.style.display = DisplayStyle.None;

                _contactsList.contentContainer.Clear();

                foreach (var contact in messageManager.Contacts)
                {
                    _contactsList.contentContainer.Add(CreateContactRow(contact));
                }

                foreach (var contact in messageManager.Contacts)
                {
                    var row = contactRowTemplate.Instantiate();
                    
                    var button = row.Q<Button>("ContactButton");
                    
                    var name = row.Q<Label>("ContactName");
                    
                    var avatarInitial = row.Q<Label>("AvatarInitial");
                    avatarInitial.text = string.IsNullOrWhiteSpace(contact.DisplayName)
                        ? "?" : contact.DisplayName.Substring(0, 1).ToUpperInvariant();
                    
                    var preview = row.Q<Label>("ContactPreview");
                    var unreadLabel = row.Q<Label>("UnreadCount");

                    var messages = messageManager.GetConversation(contact);
                    var unread = messageManager.GetUnreadCount(contact);
                    
                    name.text = contact.DisplayName;

                    if (messageManager.IsTyping(contact))
                    {
                        preview.text = "Typing...";
                    }
                    else
                    {
                        preview.text = messages.Count > 0 ? messages[^1].Text : string.Empty;
                    }

                    unreadLabel.text = unread.ToString();
                    unreadLabel.style.display = unread > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    
                    button.clicked += () => ShowConversation(contact);
                    
                    _contactsList.contentContainer.Add(row);
                }
            }
            
            private VisualElement CreateContactRow(PhoneContact contact)
            {
                var row = contactRowTemplate.Instantiate();
                var displayName = contact.DisplayName;
                var unread = messageManager.GetUnreadCount(contact);

                row.Q<Label>("ContactName").text = displayName;
                row.Q<Label>("AvatarInitial").text = 
                    string.IsNullOrWhiteSpace(displayName) 
                        ? "?" 
                        : displayName.Substring(0, 1).ToUpperInvariant();

                row.Q<Label>("ContactPreview").text = GetContactPreview(contact);

                var unreadLabel = row.Q<Label>("UnreadCount");
                unreadLabel.text = unread.ToString();
                unreadLabel.style.display = unread > 0 ? DisplayStyle.Flex : DisplayStyle.None;

                row.Q<Button>("ContactButton").clicked += () => ShowConversation(contact);

                return row;
            }

            private string GetContactPreview(PhoneContact contact)
            {
                if (messageManager.IsTyping(contact)) return "Typing...";

                var messages = messageManager.GetConversation(contact);

                return messages.Count > 0 ? messages[^1].Text : string.Empty;
            }

        #endregion

        #region Conversation

            private void ShowConversation(PhoneContact contact)
            {
                HideReplyOptions();
                
                _currentContact = contact;
                _headerTitle.text = contact.DisplayName;
                
                messageManager.MarkAsRead(contact);
                
                UpdateHomeUnreadBadge();
                
                _contactsList.style.display = DisplayStyle.None;
                _conversationList.style.display = DisplayStyle.Flex;

                RenderConversation();
                RefreshReplyOptions();
            }

            private void RenderConversation()
            {
                var content = _conversationList.contentContainer;
                content.Clear();
                
                foreach (var message in messageManager.GetConversation(_currentContact))
                {
                    content.Add(CreateMessageBubble(message.Text, message.IsFromPlayer));
                }

                if (messageManager.IsTyping(_currentContact))
                {
                    content.Add(CreateMessageBubble("...", false));
                }

                ScrollToLatestMessage();
            }
            
            private VisualElement CreateMessageBubble(string text, bool isFromPlayer)
            {
                var bubble = messageBubbleTemplate.Instantiate();
                var messageRow = bubble.Q<VisualElement>("MessageRow");
                
                messageRow.EnableInClassList("outgoing-message", isFromPlayer);
                bubble.Q<Label>("MessageText").text = text;
                
                return bubble;
            }

            private void ScrollToLatestMessage()
            {
                var content = _conversationList.contentContainer;
                if (content.childCount == 0) return;
                
                var target = content[content.childCount - 1];

                _conversationList.schedule.Execute(() =>
                {
                    if (target.parent == content)
                    {
                        _conversationList.ScrollTo(target);
                    }
                });
            }

        #endregion

        #region Replies

            private void RefreshReplyOptions()
            {
                if (_currentContact == null)
                {
                    HideReplyOptions();
                    return;
                }
                
                var contact =  _currentContact;
                
                ShowReplyOptions(
                    phoneDialogueController.GetReplies(contact),
                    choice => phoneDialogueController.SelectReply(contact, choice)
                );
            }
            
            public void ShowReplyOptions(
                IReadOnlyList<DialogueChoice> choices, 
                Action<DialogueChoice> onSelected)
            {
                var content = _replyList.contentContainer;
                content.Clear();

                if (choices != null)
                {
                    foreach (var choice in choices)
                    {
                        if (string.IsNullOrWhiteSpace(choice.text)) continue;
                        
                        content.Add(CreateReplyButton(choice, onSelected));
                    }
                }
                
                _replyArea.style.display = 
                    content.childCount > 0 
                        ? DisplayStyle.Flex 
                        : DisplayStyle.None;
            }

            private Button CreateReplyButton(
                DialogueChoice choice, 
                Action<DialogueChoice> onSelected)
            {
                var button = new Button(() => onSelected?.Invoke(choice))
                {
                    text = choice.text
                };
                
                button.AddToClassList("reply-choice");
                
                return button;
            }

            private void HideReplyOptions()
            {
                _replyArea.style.display = DisplayStyle.None;
                _replyList.contentContainer.Clear();
            }

        #endregion

        #region Notifications

            private void UpdateHomeUnreadBadge()
            {
                var totalUnread = messageManager.Contacts.Sum(messageManager.GetUnreadCount);

                _homeUnreadBadge.text = totalUnread > 99 ? "99+" : totalUnread.ToString();
                _homeUnreadBadge.style.display = 
                    totalUnread > 0
                        ? DisplayStyle.Flex
                        : DisplayStyle.None;
            }

        #endregion

        #region Event handlers

            private void OnConversationChanged(PhoneContact sender)
            {
                if (_isMessagesOpen)
                {
                    if (_currentContact == sender)
                    {
                        messageManager.MarkAsRead(sender);
                        RenderConversation();
                    }
                    else if (_currentContact == null)
                    {
                        ShowContacts();
                    }
                }
                
                UpdateHomeUnreadBadge();
            }
            
            private void OnRepliesChanged(PhoneContact contact)
            {
                if (_isMessagesOpen && _currentContact == contact)
                {
                    RefreshReplyOptions();
                }
            }

        #endregion
        
    }
}