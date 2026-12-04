//
//  ViewController.swift
//  ChatViewControlelr
//
//  Created by Tyler Fleming Cloutier on 7/25/19.
//  Copyright © 2019 SkyLab. All rights reserved.
//

import UIKit

struct Message {
    let id: Int
    let playerId: Int
    let text: String
    let timestamp: Int
    let username: String
    let worldId: Int
}

class ChatViewController: UICollectionViewController, UICollectionViewDelegateFlowLayout, InputBarAccessoryViewDelegate {

    let messageCellReuseIdentifier = "MessageCell"
    var messages: [Message] = []
    var playerId: Int = -1
    let dateFormatter = DateFormatter()

    public func setState(data: Data) {
        let json = try! JSONSerialization.jsonObject(with: data) as! [String: Any]

        playerId = json["playerId"] as! Int

        let jsonMessages = json["messages"] as? [[String: Any]] ?? []
        jsonMessages.forEach { jsonMessage in
            let message = Message(
                id: jsonMessage["id"] as! Int,
                playerId: jsonMessage["playerId"] as! Int,
                text: jsonMessage["text"] as! String,
                timestamp: jsonMessage["timestamp"] as! Int,
                username: jsonMessage["username"] as! String,
                worldId: jsonMessage["worldId"] as! Int
            )
            messages.append(message)
        }
        messages.reverse()
    }

    public func chatMessageUpdate(data: Data) {
        let jsonMessage = try! JSONSerialization.jsonObject(with: data) as! [String: Any]
        let message = Message(
            id: jsonMessage["id"] as! Int,
            playerId: jsonMessage["playerId"] as! Int,
            text: jsonMessage["text"] as! String,
            timestamp: jsonMessage["timestamp"] as! Int,
            username: jsonMessage["username"] as! String,
            worldId: jsonMessage["worldId"] as! Int
        )
        messages.append(message)
        collectionView.reloadData()
        scrollToBottom()
    }

    @IBAction func didPressBack(_ sender: UIBarButtonItem) {
        ChatManager.shared.stop()
    }

    var scrollView: UIScrollView {
        return collectionView
    }

    public let inputBar = InputBarAccessoryView()

    open var isInputBarHidden: Bool = false {
        didSet {
            isInputBarHiddenDidChange()
        }
    }

    open override var inputAccessoryView: UIView? {
        return isInputBarHidden ? nil : inputBar
    }

    open override var canBecomeFirstResponder: Bool {
        return !isInputBarHidden
    }

    override func viewWillAppear(_ animated: Bool) {
        super.viewWillAppear(animated)
        registerKeyboardNotifications()
        scrollToBottom(animated: false)
    }

    override func viewDidDisappear(_ animated: Bool) {
        super.viewWillAppear(animated)
        NotificationCenter.default.removeObserver(self)
    }

    func registerKeyboardNotifications() {
        NotificationCenter.default.addObserver(self, selector: #selector(keyboardWillDisappear), name: UIResponder.keyboardWillHideNotification, object: nil)
        NotificationCenter.default.addObserver(self, selector: #selector(keyboardWillAppear), name: UIResponder.keyboardWillShowNotification, object: nil)
    }

    var keyboardContentInset = UIEdgeInsets.zero

    @objc func keyboardWillAppear(notification: NSNotification) {
        let userInfo: NSDictionary = notification.userInfo! as NSDictionary
        let keyboardInfo = userInfo[UIResponder.keyboardFrameEndUserInfoKey] as! NSValue
        let keyboardSize = keyboardInfo.cgRectValue.size

        let contentInsets = UIEdgeInsets(top: 0, left: 0, bottom: keyboardSize.height, right: 0)
        keyboardContentInset = contentInsets

        if (keyboardSize.height > 200) { // Just so terrible, I'm sorry
            scrollToBottom()
        }
    }

    @objc func keyboardWillDisappear(notification: NSNotification) {
        keyboardContentInset = .zero
    }

    func scrollToBottom(animated: Bool = true) {
        DispatchQueue.main.asyncAfter(deadline: DispatchTime.now() + 0.1) {
            let bottomOffset = CGPoint(
                x: 0,
                y: self.scrollView.contentSize.height - (self.scrollView.bounds.size.height - self.keyboardContentInset.bottom) + self.scrollView.contentInset.bottom
            )
            self.scrollView.setContentOffset(bottomOffset, animated: animated)
        }
    }

    open func isInputBarHiddenDidChange() {
        if isInputBarHidden, isFirstResponder {
            resignFirstResponder()
        } else if !isFirstResponder {
            becomeFirstResponder()
        }
    }

    @discardableResult
    open override func resignFirstResponder() -> Bool {
        inputBar.inputTextView.resignFirstResponder()
        return super.resignFirstResponder()
    }

    // MARK: - InputBarAccessoryViewDelegate

    open func inputBar(_ inputBar: InputBarAccessoryView, didPressSendButtonWith text: String) {
        inputBar.inputTextView.text = ""
        UnityFramework
            .getInstance()?
            .sendMessageToGO(
                withName: "TouchUIController",
                functionName: "iOSSendChatMessage",
                message: text
            )
        self.collectionView.reloadData()
    }

    open func inputBar(_ inputBar: InputBarAccessoryView, textViewTextDidChangeTo text: String) { }

    open func inputBar(_ inputBar: InputBarAccessoryView, didChangeIntrinsicContentTo size: CGSize) { }

    open func inputBar(_ inputBar: InputBarAccessoryView, didSwipeTextViewWith gesture: UISwipeGestureRecognizer) { }

    override func viewDidLoad(){
        super.viewDidLoad()

        dateFormatter.dateFormat = "EE HH:mm"

        inputBar.delegate = self
        inputBar.inputTextView.placeholder = "Type your message"

        // Register cell classes
        automaticallyAdjustsScrollViewInsets = true
        collectionView.layoutMargins = UIEdgeInsets(top: 8, left: 8, bottom: 8, right: 8)
        collectionView!.register(UINib(nibName: "MessageCell", bundle: nil), forCellWithReuseIdentifier: messageCellReuseIdentifier)
        collectionView.keyboardDismissMode = .interactive
    }

    // MARK: UICollectionViewDataSource

    override func numberOfSections(in collectionView: UICollectionView) -> Int {
        return 1
    }


    override func collectionView(_ collectionView: UICollectionView, numberOfItemsInSection section: Int) -> Int {
        return messages.count
    }

    override func collectionView(_ collectionView: UICollectionView, cellForItemAt indexPath: IndexPath) -> UICollectionViewCell {
        let cell = collectionView.dequeueReusableCell(withReuseIdentifier: messageCellReuseIdentifier, for: indexPath)

        if let cell = cell as? MessageCell {
            let message = messages[indexPath.row]

            let date = Date.init(timeIntervalSince1970: TimeInterval(message.timestamp))
            let dateString = dateFormatter.string(from: date)
            cell.title.text = "[" + dateString + "] " + message.username + ":"
            cell.content.text = message.text
            cell.bubble.layer.cornerRadius = 8
            if (message.playerId == playerId) {
                cell.leftPadding.constant = 48
                cell.rightPadding.constant = 0
                cell.bubble.backgroundColor = UIColor(red: 27.0/255.0, green: 98.0/255.0, blue: 91.0/255.0, alpha: 1)
                cell.content.textColor = .white
            } else {
                cell.leftPadding.constant = 0
                cell.rightPadding.constant = 48
                cell.bubble.backgroundColor = UIColor(white: 0.95, alpha: 1)
                cell.content.textColor = UIColor(red: 60.0/255.0, green: 62.0/255.0, blue: 69.0/255.0, alpha: 1)
            }
        }

        return cell
    }

    func collectionView(_ collectionView: UICollectionView, layout collectionViewLayout: UICollectionViewLayout, sizeForItemAt indexPath: IndexPath) -> CGSize {
        let message = messages[indexPath.row]
        let size = CGSize(width: view.frame.width - 16 - 16 - 48, height: 10000)
        let estimatedFrame = NSString(string: message.text).boundingRect(with: size, options: [NSStringDrawingOptions.usesLineFragmentOrigin], attributes: [NSAttributedString.Key.font: UIFont.systemFont(ofSize: 16)], context: nil)
        return CGSize(width: view.frame.width - 16, height: estimatedFrame.height + 20 + 16 + 5)
    }
}

