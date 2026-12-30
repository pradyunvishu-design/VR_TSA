// Standalone CLI harness. Never proceed if this process can pass the privacy preflight.
#import <Foundation/Foundation.h>
extern void *PulseSpeechBegin(void);
extern int PulseSpeechPoll(void *session, char *text, int size);
extern void PulseSpeechDispose(void *session);
int main(void) {
    @autoreleasepool {
        if (NSBundle.mainBundle.infoDictionary[@"NSMicrophoneUsageDescription"] ||
            NSBundle.mainBundle.infoDictionary[@"NSSpeechRecognitionUsageDescription"]) return 2;
        void *session = PulseSpeechBegin();
        dispatch_async(dispatch_get_main_queue(), ^{
            char buffer[16] = {0};
            int status = PulseSpeechPoll(session, buffer, sizeof(buffer));
            BOOL rejected = status == 7 && buffer[0] == 0;
            PulseSpeechDispose(session);
            dispatch_async(dispatch_get_main_queue(), ^{
                if (!rejected) exit(1);
                puts("Native macOS privacy guard passed without prompting or opening a microphone.");
                exit(0);
            });
        });
        dispatch_main();
    }
}
