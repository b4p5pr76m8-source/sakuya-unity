#import <AVFoundation/AVFoundation.h>

extern "C" double SakuyaAudioOutputLatency()
{
    AVAudioSession *session = [AVAudioSession sharedInstance];
    return session.outputLatency + session.IOBufferDuration;
}
