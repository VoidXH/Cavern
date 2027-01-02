#include "bypassFilter.h"

void BypassFilter::Process(float*, int) { }

void BypassFilter::Process(float*, int, int, int) { }

Filter* BypassFilter::Clone() const {
    return new BypassFilter(*this);
}

std::string BypassFilter::ToString() const {
    return Name;
}
