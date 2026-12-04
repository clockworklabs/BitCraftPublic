//
//  Native.swift
//  BitCraftUnityBridge
//
//  Created by Tyler Fleming Cloutier on 7/24/19.
//  Copyright © 2019 SkyLab. All rights reserved.
//
import Foundation

@objc public class ChatManager: NSObject {

    var rootVC: UIViewController!
    var chatVC: ChatViewController!

    @objc public static let shared = ChatManager()

    @objc public func start(ptr: UnsafeRawPointer, length: Int) {
        let data = Data(bytes: ptr, count: length)

        let appController = GetAppController()
        rootVC = appController!.rootViewController

        let navVC = UIStoryboard(name: "Main", bundle: nil).instantiateViewController(withIdentifier: "NavigationController") as! UINavigationController
        navVC.modalPresentationStyle = UIModalPresentationStyle.overFullScreen;
        chatVC = navVC.topViewController! as? ChatViewController
        chatVC.setState(data: data)

        rootVC.present(navVC, animated: true)
    }

    @objc public func stop() {
        rootVC.dismiss(animated: true)
    }

    @objc public func messageUpdate(ptr: UnsafeRawPointer, length: Int) {
        let data = Data(bytes: ptr, count: length)
        chatVC.chatMessageUpdate(data: data)
    }
}
