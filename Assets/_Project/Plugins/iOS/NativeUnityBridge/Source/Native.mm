//
//  Native.mm
//  BitCraftUnityBridge
//
//  Created by Tyler Fleming Cloutier on 7/24/19.
//  Copyright © 2019 SkyLab. All rights reserved.
//

#include "UnityFramework/UnityFramework-Swift.h"

extern "C" {
    void iOSShowChat(void* ptr, int length) {
        [[ChatManager shared] startWithPtr: ptr length: length];
    }

    void iOSHideChat() {
        [[ChatManager shared] stop];
    }

    void iOSChatMessageUpdate(void* ptr, int length) {
        [[ChatManager shared] messageUpdateWithPtr: ptr length: length];
    }
}
