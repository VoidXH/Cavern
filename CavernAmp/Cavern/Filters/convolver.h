#ifndef CONVOLVER_H
#define CONVOLVER_H

#include <vector>

#include "../../export.h"
#include "BaseClasses/filter.h"

/// \brief Simple convolution window filter.
/// \remarks This filter is performing convolution by definition, which is faster if the window size is very small.
/// For most cases, FastConvolver is preferred.
class DLL_EXPORT Convolver : public Filter {
private:
    /// Additional impulse delay in samples.
    int delay;

    /// Impulse response to convolve with.
    std::vector<float> impulse;

    /// Samples to be copied to the beginning of the next output.
    std::vector<float> future;

    /// Sample rate of the impulse response.
    int sampleRate;

    /// Output the result and handle the future.
    void Finalize(float* samples, int len, const std::vector<float>& convolved);

public:
    /// Construct a convolver for a target impulse response.
    /// \param impulse Impulse response to convolve with
    /// \param impulseLength Length of the impulse response
    /// \param delay Additional impulse delay in samples
    Convolver(const float* impulse, int impulseLength, int delay);

    /// Construct a convolver for a target impulse response.
    /// \param impulse Impulse response to convolve with
    /// \param impulseLength Length of the impulse response
    /// \param sampleRate Sample rate of the impulse response
    /// \param delay Additional impulse delay in samples
    Convolver(const float* impulse, int impulseLength, int sampleRate, int delay);

    /// Sample rate of the filter.
    int GetSampleRate() const { return sampleRate; }
    void SetSampleRate(int value) { sampleRate = value; }

    /// Impulse response to convolve with.
    const std::vector<float>& GetImpulse() const { return impulse; }
    /// Sets the impulse response, reallocating the future cache when the length changes.
    void SetImpulse(const float* value, int length);

    /// Additional impulse delay in samples.
    int GetDelay() const { return delay; }
    void SetDelay(int value);

    /// Perform a convolution.
    static std::vector<float> Convolve(const float* a, int aLength, const float* b, int bLength);

    /// Perform a convolution with a delay.
    static std::vector<float> Convolve(const float* a, int aLength, const float* b, int bLength, int delay);

    /// Clear the future cache.
    void Reset();

    void Process(float* samples, int len) override;
    void Process(float* samples, int len, int channel, int channels) override;
    Filter* Clone() const override;

    /// Returns "Convolution".
    std::string ToString() const override;

    ~Convolver() override { }
};

#ifdef __cplusplus
extern "C" {
#endif

/// Construct a convolver for a target impulse response.
Convolver* DLL_EXPORT Convolver_Create(const float* impulse, int impulseLength, int delay);
/// Construct a convolver for a target impulse response with a sample rate.
Convolver* DLL_EXPORT Convolver_CreateWithSampleRate(const float* impulse, int impulseLength, int sampleRate, int delay);
/// Get the impulse response length.
int DLL_EXPORT Convolver_GetImpulseLength(Convolver* instance);
/// Copy the impulse response into a pre-allocated buffer.
void DLL_EXPORT Convolver_GetImpulse(Convolver* instance, float* output);
/// Get the additional impulse delay in samples.
int DLL_EXPORT Convolver_GetDelay(Convolver* instance);
/// Clear the future cache.
void DLL_EXPORT Convolver_Reset(Convolver* instance);
/// Free up a convolver's memory.
void DLL_EXPORT Convolver_Dispose(Convolver* instance);

#ifdef __cplusplus
}
#endif

#endif // CONVOLVER_H
