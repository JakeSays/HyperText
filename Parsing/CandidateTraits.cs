// Copyright 2016 Google Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Parsing;

// Properties of an encoding that call for special treatment by the detector.
[Flags]
internal enum CandidateTraits
{
    None = 0,

    // This encoding only differs from others in bytes below 0x80.
    SevenBit = 1 << 0,
    Utf7 = 1 << 1,
    Hz = 1 << 2,
    Iso2022 = 1 << 3,
    Utf8 = 1 << 4,
    DoubleUtf8 = 1 << 5,
    Utf16Or32 = 1 << 6,
    Binary = 1 << 7,
    TwoByte = 1 << 8,

    // For fonts of India, which put their letters in place of others. The statistics are not good
    // enough to detect them.
    Indic = 1 << 9,

    // The bytes from 0x80 on contain a full alphabet.
    HighAlphabet = 1 << 10,

    // The bytes from 0x80 on are mainly letters with accents.
    HighAccents = 1 << 11,
    EucJp = 1 << 12,
}
