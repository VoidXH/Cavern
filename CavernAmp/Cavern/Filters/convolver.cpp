#include <algorithm>

#include "convolver.h"

Convolver::Convolver(const float* impulse, int impulseLength, int delay) {
    sampleRate = 0;
    if (impulse != nullptr && impulseLength > 0) {
        this->impulse.assign(impulse, impulse + impulseLength);
    }
    SetDelay(delay);
}

Convolver::Convolver(const float* impulse, int impulseLength, int sampleRate, int delay) {
    this->sampleRate = sampleRate;
    if (impulse != nullptr && impulseLength > 0) {
        this->impulse.assign(impulse, impulse + impulseLength);
    }
    SetDelay(delay);
}

void Convolver::SetImpulse(const float* value, int length) {
    if (value != nullptr && length > 0) {
        impulse.assign(value, value + length);
    } else {
        impulse.clear();
    }
    if (future.size() != impulse.size()) {
        future.assign(impulse.size() + delay, 0);
    }
}

void Convolver::SetDelay(int value) {
    delay = value;
    future.assign(impulse.size() + delay, 0);
}

std::vector<float> Convolver::Convolve(const float* a, int aLength, const float* b, int bLength) {
    std::vector<float> convolved(aLength + bLength, 0);
    for (int i = 0; i < aLength; ++i) {
        for (int j = 0; j < bLength; ++j) {
            convolved[i + j] += a[i] * b[j];
        }
    }
    return convolved;
}

std::vector<float> Convolver::Convolve(const float* a, int aLength, const float* b, int bLength, int delay) {
    std::vector<float> convolved(aLength + bLength + delay, 0);
    for (int i = 0; i < aLength; ++i) {
        for (int j = 0; j < bLength; ++j) {
            convolved[i + j + delay] += a[i] * b[j];
        }
    }
    return convolved;
}

void Convolver::Reset() {
    std::fill(future.begin(), future.end(), 0);
}

void Convolver::Process(float* samples, int len) {
    if (samples == nullptr || len <= 0) {
        return;
    }

    std::vector<float> convolved;
    if (delay == 0) {
        convolved = Convolve(samples, len, impulse.data(), (int)impulse.size());
    } else {
        convolved = Convolve(samples, len, impulse.data(), (int)impulse.size(), delay);
    }
    Finalize(samples, len, convolved);
}

void Convolver::Process(float* samples, int len, int channel, int channels) {
    if (samples == nullptr || len <= 0 || channel < 0 || channels <= 0) {
        return;
    }

    int channelSize = len / channels;
    std::vector<float> singleChannel(channelSize);
    for (int i = 0; i < channelSize; i++) {
        singleChannel[i] = samples[i * channels + channel];
    }
    Process(singleChannel.data(), channelSize);
    for (int i = 0; i < channelSize; i++) {
        samples[i * channels + channel] = singleChannel[i];
    }
}

Filter* Convolver::Clone() const {
    return new Convolver(impulse.data(), (int)impulse.size(), sampleRate, delay);
}

std::string Convolver::ToString() const {
    return "Convolution";
}

void Convolver::Finalize(float* samples, int len, const std::vector<float>& convolved) {
    int delayedImpulse = (int)impulse.size() + delay;
    if (len > delayedImpulse) {
        // Drain cache
        for (int i = 0; i < len; i++) {
            samples[i] = convolved[i];
        }
        for (int sample = 0; sample < delayedImpulse; ++sample) {
            samples[sample] += future[sample];
        }
        // Fill cache
        for (int sample = 0; sample < delayedImpulse; ++sample) {
            future[sample] = convolved[len + sample];
        }
    } else {
        // Drain cache
        for (int sample = 0; sample < len; ++sample) {
            samples[sample] = convolved[sample] + future[sample];
        }
        // Move cache
        int futureEnd = delayedImpulse - len;
        for (int i = 0; i < futureEnd; i++) {
            future[i] = future[len + i];
        }
        for (int i = futureEnd; i < delayedImpulse; i++) {
            future[i] = 0;
        }
        // Merge cache
        for (int sample = 0; sample < delayedImpulse; ++sample) {
            future[sample] += convolved[sample + len];
        }
    }
}

Convolver* DLL_EXPORT Convolver_Create(const float* impulse, int impulseLength, int delay) {
    return new Convolver(impulse, impulseLength, delay);
}

Convolver* DLL_EXPORT Convolver_CreateWithSampleRate(const float* impulse, int impulseLength, int sampleRate, int delay) {
    return new Convolver(impulse, impulseLength, sampleRate, delay);
}

int DLL_EXPORT Convolver_GetImpulseLength(Convolver* instance) {
    return (int)instance->GetImpulse().size();
}

void DLL_EXPORT Convolver_GetImpulse(Convolver* instance, float* output) {
    const std::vector<float>& impulse = instance->GetImpulse();
    if (output != nullptr) {
        for (size_t i = 0; i < impulse.size(); i++) {
            output[i] = impulse[i];
        }
    }
}

int DLL_EXPORT Convolver_GetDelay(Convolver* instance) {
    return instance->GetDelay();
}

void DLL_EXPORT Convolver_Reset(Convolver* instance) {
    instance->Reset();
}

void DLL_EXPORT Convolver_Dispose(Convolver* instance) {
    delete instance;
}
