# Third-party notices

Parts of this repository are derived from the projects below. Each derived source file also keeps the copyright header of its original.

## Blink's HTML parser (Chromium)

Used in these files of `Parsing/`: `HtmlTokenizer*.cs`, `HtmlToken.cs`, `CharacterReferenceReader.cs`, `HtmlTagTokenFactory.cs`, `HtmlTreeBuilder*.cs`, `HtmlConstructionSite.cs`, `OpenElementStack.cs`, `ActiveFormattingElements.cs`, `ElementTraitTable.cs`, `DoctypeModeTable.cs`, `MetaCharsetScanner.cs`, `MetaCharsetAttributes.cs`, `HtmlIntegerParser.cs`, `HtmlNumberParser.cs`, `SourceViewBuilder.cs`

In some of the files, the disclaimer has GOOGLE INC., APPLE COMPUTER, INC., or APPLE INC. AND ITS CONTRIBUTORS, in place of APPLE INC. The rest of the text is the same, except that two files lack the line that starts with PROCUREMENT.

```
Copyright (C) 2006, 2008, 2009, 2010, 2011, 2013, 2014 Apple Inc. All Rights Reserved.
Copyright (C) 2009 Torch Mobile, Inc. http://www.torchmobile.com/
Copyright (C) 2010, 2013 Google, Inc. All Rights Reserved.
Copyright (C) 2012 Company 100, Inc. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions
are met:
1. Redistributions of source code must retain the above copyright
   notice, this list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright
   notice, this list of conditions and the following disclaimer in the
   documentation and/or other materials provided with the distribution.

THIS SOFTWARE IS PROVIDED BY APPLE INC. ``AS IS'' AND ANY
EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL APPLE INC. OR
CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

## Chromium

Used in: the lists of tags, attributes, character references and color keywords in `Tools/TableGenerator/Definitions/`, and Blink's own test cases in `Tests/Parsing.Tests/`

Also used in these files of `Parsing/`: `TemplatePatch.cs`, with the line `Copyright 2026 The Chromium Authors`, and `HtmlSanitizer*.cs` and `SanitizerPresets.cs`, with the line `Copyright 2024 The Chromium Authors`

Also used in these files of `Parsing/`: `HtmlDimensionParser.cs`, `HtmlDimensionListParser.cs`, `SourceSetParser.cs` and `ImageCandidateSelector.cs`, with the line `Copyright (C) 2013 Google Inc. All rights reserved.` and with Google Inc. in place of Google LLC. The last two also have the line `Copyright (C) 2013 Apple Inc. All rights reserved.` The rest of the text is the same.

```
Copyright 2015 The Chromium Authors

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are
met:

   * Redistributions of source code must retain the above copyright
notice, this list of conditions and the following disclaimer.
   * Redistributions in binary form must reproduce the above
copyright notice, this list of conditions and the following disclaimer
in the documentation and/or other materials provided with the
distribution.
   * Neither the name of Google LLC nor the names of its
contributors may be used to endorse or promote products derived from
this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
"AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

## Compact Encoding Detector

Used in: `Parsing/EncodingStatistics/`, which includes the license as `LICENSE`, and `Tests/Parsing.Tests/TestData/EncodingSamples.txt`

Also used in these files of `Parsing/`: `EncodingDetection.cs`, `PairScorer.cs`, `EncodingScores.cs`, `EncodingExpectations.cs`, `EncodingStatistics.cs`, `EncodingHintTable.cs`, `PairScoreTable.cs`, `EncodingCandidate.cs`, `EncodingCandidateInfo.cs`, `CandidateTraits.cs`, `FirstBytesCheck.cs`, `BinaryCheck.cs`, `LatinLanguageCheck.cs`, `TagTextScanner.cs` and all files whose name ends with `SequenceCheck.cs`

```
Copyright 2016 Google Inc.

Licensed under the Apache License, Version 2.0 (the "License");
you may not use this file except in compliance with the License.
You may obtain a copy of the License at

     http://www.apache.org/licenses/LICENSE-2.0

Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS,
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
See the License for the specific language governing permissions and
limitations under the License.
```

## Unicode data

Used in: `Dom/Addresses/DomainCharacters.txt`, which was converted from the Unicode Character Database and from the table for Unicode Technical Standard 46

```
UNICODE LICENSE V3

COPYRIGHT AND PERMISSION NOTICE

Copyright © 2016-2025 Unicode, Inc.

NOTICE TO USER: Carefully read the following legal agreement. BY
DOWNLOADING, INSTALLING, COPYING OR OTHERWISE USING DATA FILES, AND/OR
SOFTWARE, YOU UNEQUIVOCALLY ACCEPT, AND AGREE TO BE BOUND BY, ALL OF THE
TERMS AND CONDITIONS OF THIS AGREEMENT. IF YOU DO NOT AGREE, DO NOT
DOWNLOAD, INSTALL, COPY, DISTRIBUTE OR USE THE DATA FILES OR SOFTWARE.

Permission is hereby granted, free of charge, to any person obtaining a
copy of data files and any associated documentation (the "Data Files") or
software and any associated documentation (the "Software") to deal in the
Data Files or Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, and/or sell
copies of the Data Files or Software, and to permit persons to whom the
Data Files or Software are furnished to do so, provided that either (a)
this copyright and permission notice appear with all copies of the Data
Files or Software, or (b) this copyright and permission notice appear in
associated Documentation.

THE DATA FILES AND SOFTWARE ARE PROVIDED "AS IS", WITHOUT WARRANTY OF ANY
KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF
THIRD PARTY RIGHTS.

IN NO EVENT SHALL THE COPYRIGHT HOLDER OR HOLDERS INCLUDED IN THIS NOTICE
BE LIABLE FOR ANY CLAIM, OR ANY SPECIAL INDIRECT OR CONSEQUENTIAL DAMAGES,
OR ANY DAMAGES WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS,
WHETHER IN AN ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION,
ARISING OUT OF OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THE DATA
FILES OR SOFTWARE.

Except as contained in this notice, the name of a copyright holder shall
not be used in advertising or otherwise to promote the sale, use or other
dealings in these Data Files or Software without prior written
authorization of the copyright holder.
```

## US English dictionary

Used in: `Editing/Resources/en_US.aff` and `Editing/Resources/en_US.dic`. They come from SCOWL (Spell Checker Oriented Word Lists), Copyright 2000-2011 by Kevin Atkinson. The file `Editing/Resources/en_US.license.txt` contains the licenses of SCOWL and of the lists in it, and they have to be distributed together with the dictionary.

## Frequencies of English words

Used in: `Editing/Resources/en_US.freq`, which was converted from two lists:

- The words come from wordfreq by Robyn Speer, under the Creative Commons Attribution-ShareAlike 4.0 license (<https://creativecommons.org/licenses/by-sa/4.0/>). The same license applies to `en_US.freq`. The sources of wordfreq, among them Google Books Ngrams (<http://books.google.com/ngrams>), OpenSubtitles (<http://www.opensubtitles.org/>) and the SUBTLEX lists by Marc Brysbaert et al., are in `Editing/Resources/wordfreq.notice.md`.
- The pairs of words come from SymSpell by Wolf Garbe, under the MIT license in `Editing/Resources/SymSpell.license.txt`.

## html5lib tests

Used in: `Tests/Parsing.Tests/TestData/Html5Lib/`, which includes the license as `LICENSE` and the authors as `AUTHORS.rst`

## Web Platform Tests

Used in: `Tests/Parsing.Tests/TestData/Html5Lib/TreeConstruction/`. That directory is the copy of the html5lib tests from the Web Platform Tests, which have changed some files and added others.

Also used in: `Parsing/EncodingIndexes/`, `EncodingLabels.txt` and `SingleByteIndexes.txt` in `Tools/TableGenerator/Definitions/`, and the cases in `CharacterEncodingDecoderTests.cs` and `HtmlDecoderTests.cs`. The Web Platform Tests contain the tables of the Encoding Standard, and these files were converted from them.

Also used in: `Tests/Parsing.Tests/TestData/Sanitizer/`, `Tests/Parsing.Tests/TestData/XPath/` and `Tests/Dom.Tests/TestData/Addresses/`, which contain copies of the test cases for the sanitizer, for XPath and for web addresses, and the cases in the files of `Tests/` whose comments mention the Web Platform Tests

Also used in: `Tools/TableGenerator/Definitions/Interfaces/`, which contains copies of the interface definitions of the web standards

```
The 3-Clause BSD License

Copyright © web-platform-tests contributors

Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer in the documentation and/or other materials provided with the distribution.
3. Neither the name of the copyright holder nor the names of its contributors may be used to endorse or promote products derived from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```
