# OpenCC dictionaries for Musebase

TSCharacters.txt and TSPhrases.txt are unmodified [OpenCC 1.1.9 dictionaries](https://github.com/BYVoid/OpenCC/tree/ver.1.1.9/data/dictionary) from the OpenCC contributors. Their Apache 2.0 license is included in LICENSE.

The Chinese edition and preview use a managed implementation of the [t2s profile](https://github.com/BYVoid/OpenCC/blob/ver.1.1.9/data/config/t2s.json). It matches the longest phrase before single characters and uses the first candidate. The original lyrics and time tags stay unchanged. Mappings that would change UTF-16 offsets are skipped individually.

LyricsVariants.txt contains Musebase display preferences applied after t2s. Keep these rules length-preserving and use the simplified spelling on the left when the first pass has already converted part of a word. Avoid applying a blanket Taiwan-to-traditional conversion to songs that mix simplified and traditional text.
