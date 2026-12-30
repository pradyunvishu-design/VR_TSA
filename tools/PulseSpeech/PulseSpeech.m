// PULSE macOS player plug-in. One retained handle per press. No cross-thread
// calls into managed code and no recording, files, speech servers or partial text.
#import <AVFoundation/AVFoundation.h>
#import <Foundation/Foundation.h>
#import <Speech/Speech.h>

typedef NS_ENUM(int, PulseSignal) {
    Idle, Listening, Transcript, Prompt, NoMatch, Denied, MissingEnglish, Unavailable
};

@interface PulseCapture : NSObject
@property (nonatomic, strong) AVAudioEngine *engine;
@property (nonatomic, strong) SFSpeechRecognizer *recognizer;
@property (nonatomic, strong) SFSpeechAudioBufferRecognitionRequest *request;
@property (nonatomic, strong) SFSpeechRecognitionTask *task;
@property (nonatomic) BOOL tapInstalled;
@property (atomic) BOOL stopped;
@property (atomic) BOOL cancelled;
@property (nonatomic) PulseSignal pending;
@property (nonatomic, copy) NSString *text;
- (void)begin;
- (void)finishAudio;
- (void)dispose;
@end

@implementation PulseCapture
- (void)publish:(PulseSignal)signal text:(NSString *)text {
    @synchronized (self) {
        if (self.cancelled) return;
        self.text = text;
        self.pending = signal;
    }
}

- (void)begin {
    if (self.cancelled || self.stopped) return;
    NSDictionary *info = NSBundle.mainBundle.infoDictionary;
    // Missing privacy descriptions can terminate a macOS app before it can recover.
    if (![info[@"NSMicrophoneUsageDescription"] length] ||
        ![info[@"NSSpeechRecognitionUsageDescription"] length]) {
        [self publish:Unavailable text:nil];
        return;
    }
    SFSpeechRecognizerAuthorizationStatus speech = SFSpeechRecognizer.authorizationStatus;
    if (speech == SFSpeechRecognizerAuthorizationStatusNotDetermined) {
        [SFSpeechRecognizer requestAuthorization:^(SFSpeechRecognizerAuthorizationStatus status) {
            (void)status; // Permission never implicitly starts capture.
        }];
        [self publish:Prompt text:nil];
        return;
    }
    if (speech != SFSpeechRecognizerAuthorizationStatusAuthorized) {
        [self publish:Denied text:nil];
        return;
    }
    self.recognizer = [[SFSpeechRecognizer alloc] initWithLocale:
        [NSLocale localeWithLocaleIdentifier:@"en-US"]];
    if (!self.recognizer.supportsOnDeviceRecognition || !self.recognizer.isAvailable) {
        [self publish:MissingEnglish text:nil];
        return;
    }
    AVAuthorizationStatus mic = [AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeAudio];
    if (mic == AVAuthorizationStatusNotDetermined) {
        [AVCaptureDevice requestAccessForMediaType:AVMediaTypeAudio completionHandler:^(BOOL granted) {
            (void)granted;
        }];
        [self publish:Prompt text:nil];
        return;
    }
    if (mic != AVAuthorizationStatusAuthorized) {
        [self publish:Denied text:nil];
        return;
    }
    if (self.cancelled || self.stopped) return;
    self.engine = [[AVAudioEngine alloc] init];
    AVAudioInputNode *input = self.engine.inputNode;
    AVAudioFormat *format = [input outputFormatForBus:0];
    if (format.channelCount == 0 || format.sampleRate <= 0) {
        [self publish:Unavailable text:nil];
        return;
    }

    SFSpeechAudioBufferRecognitionRequest *request = [[SFSpeechAudioBufferRecognitionRequest alloc] init];
    request.requiresOnDeviceRecognition = YES;
    request.shouldReportPartialResults = NO;
    request.taskHint = SFSpeechRecognitionTaskHintConfirmation;
    self.request = request;
    __weak PulseCapture *weakSelf = self;
    self.task = [self.recognizer recognitionTaskWithRequest:request
        resultHandler:^(SFSpeechRecognitionResult *result, NSError *error) {
            if (error == nil && !result.isFinal) return;
            dispatch_async(dispatch_get_main_queue(), ^{
                PulseCapture *capture = weakSelf;
                if (!capture || capture.cancelled || !capture.task) return;
                [capture finishAudio];
                capture.task = nil;
                NSString *text = result.isFinal ? result.bestTranscription.formattedString : nil;
                [capture publish:text.length ? Transcript : NoMatch text:text];
            });
        }];
    if (!self.task || self.cancelled || self.stopped) {
        [self publish:Unavailable text:nil];
        return;
    }
    [input installTapOnBus:0 bufferSize:1024 format:format
        block:^(AVAudioPCMBuffer *buffer, AVAudioTime *time) {
            (void)time;
            [request appendAudioPCMBuffer:buffer];
        }];
    self.tapInstalled = YES;
    [self.engine prepare];
    NSError *error = nil;
    if (self.cancelled || self.stopped || ![self.engine startAndReturnError:&error]) {
        [self dispose];
        [self publish:Unavailable text:nil];
        return;
    }
    [self publish:Listening text:nil];
    // Also bound hardware capture if the game thread stalls.
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 8 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{
        [weakSelf finishAudio];
    });
}

- (void)finishAudio {
    self.stopped = YES;
    if (self.tapInstalled) {
        [self.engine.inputNode removeTapOnBus:0];
        self.tapInstalled = NO;
    }
    [self.engine stop];
    self.engine = nil;
    [self.request endAudio];
    self.request = nil;
}

- (void)dispose {
    [self finishAudio];
    [self.task cancel];
    self.task = nil;
    self.recognizer = nil;
}
@end

#define API __attribute__((visibility("default")))
API void *PulseSpeechBegin(void) {
    PulseCapture *capture = [[PulseCapture alloc] init];
    dispatch_async(dispatch_get_main_queue(), ^{
        @try { [capture begin]; }
        @catch (NSException *exception) {
            (void)exception;
            [capture dispose];
            [capture publish:Unavailable text:nil];
        }
    });
    return (__bridge_retained void *)capture;
}

API void PulseSpeechStop(void *handle) {
    PulseCapture *capture = (__bridge PulseCapture *)handle;
    capture.stopped = YES;
    dispatch_async(dispatch_get_main_queue(), ^{ [capture finishAudio]; });
}

API int PulseSpeechPoll(void *handle, char *text, int capacity) {
    PulseCapture *capture = (__bridge PulseCapture *)handle;
    @synchronized (capture) {
        PulseSignal signal = capture.pending;
        capture.pending = Idle;
        if (signal == Transcript &&
            (!text || capacity < 1 ||
             ![capture.text getCString:text maxLength:(NSUInteger)capacity encoding:NSUTF8StringEncoding])) {
            signal = NoMatch;
        }
        capture.text = nil;
        return signal;
    }
}

API void PulseSpeechDispose(void *handle) {
    PulseCapture *capture = (__bridge_transfer PulseCapture *)handle;
    capture.cancelled = YES;
    dispatch_async(dispatch_get_main_queue(), ^{ [capture dispose]; });
}
