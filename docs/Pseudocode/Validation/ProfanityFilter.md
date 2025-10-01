# Profanity Filter Pseudocode
## Asteroids Royale 3D - Name Validation System

**Version**: 1.0.0
**Phase**: SPARC Pseudocode
**Author**: Pseudocode Specialist
**Date**: 2025-09-30

---

## Table of Contents

1. [Overview](#overview)
2. [Data Structures](#data-structures)
3. [Core Algorithms](#core-algorithms)
4. [Complexity Analysis](#complexity-analysis)
5. [Edge Cases](#edge-cases)
6. [Integration Points](#integration-points)

---

## Overview

This document provides complete algorithmic specifications for a multi-layered profanity filter system designed for real-time username validation in a mobile multiplayer game environment.

**Design Goals**:
- Real-time validation (< 16ms on mobile)
- Multi-language support (Unicode-aware)
- Context-aware filtering (minimize false positives)
- Bypass-resistant (handle l33t speak, character substitution)
- Memory efficient (< 2MB footprint)

---

## Data Structures

### 1. Trie-based Blacklist Index

```
STRUCTURE: ProfanityTrie
PURPOSE: Efficient O(m) lookup for blacklisted words
MEMORY: ~1.5MB for 10,000 words

STRUCTURE:
    TrieNode:
        children: Map<character, TrieNode>
        isEndOfWord: boolean
        severity: integer (1-5)
        language: string
        variants: Set<string>

    ProfanityTrie:
        root: TrieNode
        wordCount: integer
        languages: Set<string>

OPERATIONS:
    insert(word, severity, language): O(m) where m = word length
    search(word): O(m)
    searchWithVariants(word): O(m * k) where k = variant count
    getAllMatches(text): O(n * m) where n = text length
```

### 2. Pattern Cache

```
STRUCTURE: PatternCache
PURPOSE: Cache compiled regex patterns for performance

STRUCTURE:
    PatternEntry:
        pattern: CompiledRegex
        severity: integer
        language: string
        lastUsed: timestamp
        hitCount: integer

    PatternCache:
        cache: LRU_Map<patternKey, PatternEntry>
        maxSize: 100
        ttl: 3600 seconds

OPERATIONS:
    get(patternKey): O(1)
    set(patternKey, pattern): O(1)
    evict(): O(1) - removes least recently used
    clear(): O(1)
```

### 3. Unicode Normalization Map

```
STRUCTURE: UnicodeNormalizer
PURPOSE: Handle character substitution and l33t speak

CONSTANTS:
    SUBSTITUTION_MAP = {
        '0': ['o', 'O'],
        '1': ['i', 'I', 'l', 'L'],
        '3': ['e', 'E'],
        '4': ['a', 'A'],
        '5': ['s', 'S'],
        '7': ['t', 'T'],
        '8': ['b', 'B'],
        '@': ['a', 'A'],
        '$': ['s', 'S'],
        '!': ['i', 'I'],
        // Unicode lookalikes
        'а': ['a'], // Cyrillic
        'е': ['e'], // Cyrillic
        'о': ['o'], // Cyrillic
        // ... additional mappings
    }

OPERATIONS:
    normalize(text): O(n)
    generateVariants(word): O(2^k) where k = substitutable chars
    expandWithVariants(word): O(k * m)
```

### 4. Context Analysis Structure

```
STRUCTURE: ContextAnalyzer
PURPOSE: Reduce false positives through context analysis

STRUCTURE:
    ContextWindow:
        tokens: Array<string>
        windowSize: integer = 3

    SafeWord:
        word: string
        contexts: Set<string>
        frequency: float

    WhitelistContext:
        safeWords: Map<string, SafeWord>
        safePatterns: Set<string>

OPERATIONS:
    isContextSafe(word, surroundingTokens): O(k) where k = window size
    checkWhitelist(word): O(1)
    analyzeContext(fullText, matchPosition): O(w) where w = window size
```

---

## Core Algorithms

### Algorithm 1: Primary Validation Flow

```
ALGORITHM: ValidateUsername
INPUT: username (string), language (string = 'en')
OUTPUT: ValidationResult {
    isValid: boolean,
    reason: string,
    severity: integer,
    suggestions: Array<string>
}

CONSTANTS:
    MAX_USERNAME_LENGTH = 20
    MIN_USERNAME_LENGTH = 3
    MAX_VALIDATION_TIME_MS = 16

BEGIN
    startTime ← GetCurrentTime()

    // Phase 1: Basic validation
    IF Length(username) < MIN_USERNAME_LENGTH THEN
        RETURN {
            isValid: false,
            reason: "Username too short",
            severity: 0,
            suggestions: []
        }
    END IF

    IF Length(username) > MAX_USERNAME_LENGTH THEN
        RETURN {
            isValid: false,
            reason: "Username too long",
            severity: 0,
            suggestions: []
        }
    END IF

    // Phase 2: Normalize and prepare
    normalized ← NormalizeText(username)
    tokens ← Tokenize(normalized)

    // Phase 3: Multi-layer filtering
    blacklistResult ← CheckBlacklist(normalized, language)
    IF blacklistResult.found THEN
        RETURN CreateRejectionResult(blacklistResult)
    END IF

    // Phase 4: Pattern-based detection
    patternResult ← CheckPatterns(normalized, language)
    IF patternResult.found THEN
        RETURN CreateRejectionResult(patternResult)
    END IF

    // Phase 5: Context-aware validation
    contextResult ← AnalyzeContext(username, tokens, language)
    IF contextResult.suspicious THEN
        RETURN CreateWarningResult(contextResult)
    END IF

    // Phase 6: Performance check
    elapsedTime ← GetCurrentTime() - startTime
    IF elapsedTime > MAX_VALIDATION_TIME_MS THEN
        LogPerformanceWarning(username, elapsedTime)
    END IF

    RETURN {
        isValid: true,
        reason: "Valid username",
        severity: 0,
        suggestions: []
    }
END
```

### Algorithm 2: Blacklist Checking with Trie

```
ALGORITHM: CheckBlacklist
INPUT: text (string), language (string)
OUTPUT: BlacklistResult {
    found: boolean,
    matches: Array<Match>,
    severity: integer
}

STRUCTURE Match:
    word: string
    position: integer
    length: integer
    severity: integer

BEGIN
    matches ← []
    text ← ToLowerCase(text)
    maxSeverity ← 0

    // Scan text with sliding window
    FOR i ← 0 TO Length(text) - 1 DO
        current ← text[i]

        // Skip non-alphabetic characters
        IF NOT IsAlphabetic(current) THEN
            CONTINUE
        END IF

        // Trie traversal
        node ← profanityTrie.root
        j ← i

        WHILE j < Length(text) AND node IS NOT NULL DO
            char ← text[j]

            // Handle special characters
            IF NOT IsAlphabetic(char) THEN
                j ← j + 1
                CONTINUE
            END IF

            normalizedChar ← NormalizeCharacter(char)

            // Try exact match
            IF node.children.has(normalizedChar) THEN
                node ← node.children.get(normalizedChar)

                // Check if end of word
                IF node.isEndOfWord THEN
                    match ← {
                        word: text.substring(i, j + 1),
                        position: i,
                        length: j + 1 - i,
                        severity: node.severity
                    }
                    matches.append(match)
                    maxSeverity ← MAX(maxSeverity, node.severity)
                END IF

                j ← j + 1
            ELSE
                // Try variant matching
                variants ← GetCharacterVariants(normalizedChar)
                matched ← false

                FOR EACH variant IN variants DO
                    IF node.children.has(variant) THEN
                        node ← node.children.get(variant)
                        matched ← true
                        BREAK
                    END IF
                END FOR

                IF NOT matched THEN
                    BREAK
                END IF

                j ← j + 1
            END IF
        END WHILE
    END FOR

    RETURN {
        found: Length(matches) > 0,
        matches: matches,
        severity: maxSeverity
    }
END
```

### Algorithm 3: Pattern-Based Detection

```
ALGORITHM: CheckPatterns
INPUT: text (string), language (string)
OUTPUT: PatternResult {
    found: boolean,
    patterns: Array<PatternMatch>,
    severity: integer
}

CONSTANTS:
    PATTERNS = [
        // L33t speak variations
        {
            pattern: "[a@4][s$5][s$5]",
            severity: 4,
            description: "Common substitution pattern"
        },
        // Repeated character bypass
        {
            pattern: "(\w)\1{2,}",
            severity: 2,
            description: "Repeated character pattern"
        },
        // Unicode homoglyphs
        {
            pattern: "[аеорсухАЕОРСУХ]", // Cyrillic lookalikes
            severity: 3,
            description: "Unicode homoglyph"
        },
        // Zero-width characters
        {
            pattern: "[\u200B-\u200D\uFEFF]",
            severity: 5,
            description: "Zero-width character"
        }
    ]

BEGIN
    patternMatches ← []
    maxSeverity ← 0

    // Normalize text for pattern matching
    normalized ← NormalizeForPatterns(text)

    FOR EACH patternDef IN PATTERNS DO
        // Check pattern cache
        cachedPattern ← patternCache.get(patternDef.pattern)

        IF cachedPattern IS NULL THEN
            // Compile and cache pattern
            compiled ← CompileRegex(patternDef.pattern, CASE_INSENSITIVE | UNICODE)
            cachedPattern ← {
                pattern: compiled,
                severity: patternDef.severity,
                language: language,
                lastUsed: GetCurrentTime(),
                hitCount: 0
            }
            patternCache.set(patternDef.pattern, cachedPattern)
        END IF

        // Execute pattern matching
        matches ← cachedPattern.pattern.findAll(normalized)

        FOR EACH match IN matches DO
            // Verify match is not a false positive
            IF NOT IsWhitelisted(match.text) THEN
                patternMatch ← {
                    text: match.text,
                    position: match.index,
                    pattern: patternDef.pattern,
                    severity: patternDef.severity,
                    description: patternDef.description
                }
                patternMatches.append(patternMatch)
                maxSeverity ← MAX(maxSeverity, patternDef.severity)
            END IF
        END FOR

        // Update cache statistics
        cachedPattern.lastUsed ← GetCurrentTime()
        cachedPattern.hitCount ← cachedPattern.hitCount + Length(matches)
    END FOR

    RETURN {
        found: Length(patternMatches) > 0,
        patterns: patternMatches,
        severity: maxSeverity
    }
END
```

### Algorithm 4: Context-Aware Analysis

```
ALGORITHM: AnalyzeContext
INPUT: originalText (string), tokens (Array<string>), language (string)
OUTPUT: ContextResult {
    suspicious: boolean,
    confidence: float,
    reason: string
}

CONSTANTS:
    CONTEXT_WINDOW_SIZE = 3
    SUSPICION_THRESHOLD = 0.7
    SAFE_WORDS = LoadSafeWordList(language)

BEGIN
    suspicionScore ← 0.0
    totalChecks ← 0
    reasons ← []

    // Check each token in context
    FOR i ← 0 TO Length(tokens) - 1 DO
        token ← tokens[i]

        // Skip very short tokens
        IF Length(token) < 3 THEN
            CONTINUE
        END IF

        // Extract context window
        contextBefore ← GetTokensInRange(tokens, i - CONTEXT_WINDOW_SIZE, i - 1)
        contextAfter ← GetTokensInRange(tokens, i + 1, i + CONTEXT_WINDOW_SIZE)

        // Check if token is in safe word list with matching context
        IF SAFE_WORDS.has(token) THEN
            safeWord ← SAFE_WORDS.get(token)

            // Verify context matches safe patterns
            IF MatchesSafeContext(contextBefore, contextAfter, safeWord.contexts) THEN
                // Token is safe in this context
                suspicionScore ← suspicionScore - 0.2
                CONTINUE
            END IF
        END IF

        // Check for suspicious patterns in context

        // 1. Unusual character mixing
        IF HasMixedScripts(token) THEN
            suspicionScore ← suspicionScore + 0.3
            reasons.append("Mixed character scripts")
            totalChecks ← totalChecks + 1
        END IF

        // 2. Excessive special characters
        specialCharRatio ← CountSpecialCharacters(token) / Length(token)
        IF specialCharRatio > 0.3 THEN
            suspicionScore ← suspicionScore + 0.2
            reasons.append("High special character ratio")
            totalChecks ← totalChecks + 1
        END IF

        // 3. Repeated patterns suggesting obfuscation
        IF HasRepeatedObfuscationPattern(token) THEN
            suspicionScore ← suspicionScore + 0.4
            reasons.append("Obfuscation pattern detected")
            totalChecks ← totalChecks + 1
        END IF

        // 4. Phonetic similarity to known words
        IF HasPhoneticSimilarityToBlacklist(token) THEN
            suspicionScore ← suspicionScore + 0.5
            reasons.append("Phonetic similarity")
            totalChecks ← totalChecks + 1
        END IF
    END FOR

    // Normalize suspicion score
    IF totalChecks > 0 THEN
        normalizedScore ← suspicionScore / totalChecks
    ELSE
        normalizedScore ← 0.0
    END IF

    // Clamp score to [0, 1]
    finalScore ← CLAMP(normalizedScore, 0.0, 1.0)

    RETURN {
        suspicious: finalScore >= SUSPICION_THRESHOLD,
        confidence: finalScore,
        reason: JOIN(reasons, ", ")
    }
END

SUBROUTINE: HasMixedScripts
INPUT: text (string)
OUTPUT: boolean

BEGIN
    scripts ← SET()

    FOR EACH char IN text DO
        script ← GetUnicodeScript(char)

        // Ignore common/neutral scripts
        IF script NOT IN ['Common', 'Inherited', 'Latin'] THEN
            scripts.add(script)
        END IF
    END FOR

    // Mixed if more than one non-Latin script
    RETURN Size(scripts) > 1
END

SUBROUTINE: HasPhoneticSimilarityToBlacklist
INPUT: token (string)
OUTPUT: boolean

CONSTANTS:
    PHONETIC_THRESHOLD = 0.8

BEGIN
    // Convert to phonetic representation (e.g., Soundex, Metaphone)
    phoneticCode ← GeneratePhoneticCode(token)

    // Check against phonetic codes of blacklisted words
    FOR EACH blacklistedWord IN GetBlacklistWords() DO
        blacklistedCode ← GeneratePhoneticCode(blacklistedWord)

        similarity ← PhoneticSimilarity(phoneticCode, blacklistedCode)

        IF similarity >= PHONETIC_THRESHOLD THEN
            RETURN true
        END IF
    END FOR

    RETURN false
END
```

### Algorithm 5: Text Normalization

```
ALGORITHM: NormalizeText
INPUT: text (string)
OUTPUT: normalized (string)

PURPOSE: Prepare text for validation by handling:
    - Unicode normalization (NFD → NFC)
    - Case folding
    - Diacritic removal
    - Whitespace normalization
    - Zero-width character removal
    - Homoglyph replacement

BEGIN
    // Step 1: Unicode normalization (NFD decomposition)
    decomposed ← UnicodeNormalize(text, 'NFD')

    // Step 2: Remove combining diacritical marks
    withoutDiacritics ← RemoveCombiningMarks(decomposed)

    // Step 3: Normalize to NFC (composed form)
    normalized ← UnicodeNormalize(withoutDiacritics, 'NFC')

    // Step 4: Case folding (locale-aware)
    lowercased ← CaseFold(normalized)

    // Step 5: Remove zero-width characters
    cleaned ← RemoveZeroWidthCharacters(lowercased)

    // Step 6: Replace homoglyphs with ASCII equivalents
    asciiSafe ← ReplaceHomoglyphs(cleaned)

    // Step 7: Normalize whitespace
    trimmed ← NormalizeWhitespace(asciiSafe)

    // Step 8: Remove duplicate characters (but preserve doubles)
    deduplicated ← RemoveExcessiveDuplicates(trimmed)

    RETURN deduplicated
END

SUBROUTINE: RemoveZeroWidthCharacters
INPUT: text (string)
OUTPUT: cleaned (string)

CONSTANTS:
    ZERO_WIDTH_CHARS = [
        '\u200B', // Zero-width space
        '\u200C', // Zero-width non-joiner
        '\u200D', // Zero-width joiner
        '\uFEFF', // Zero-width no-break space
        '\u2060', // Word joiner
        '\u180E'  // Mongolian vowel separator
    ]

BEGIN
    result ← ""

    FOR EACH char IN text DO
        IF char NOT IN ZERO_WIDTH_CHARS THEN
            result ← result + char
        END IF
    END FOR

    RETURN result
END

SUBROUTINE: ReplaceHomoglyphs
INPUT: text (string)
OUTPUT: replaced (string)

CONSTANTS:
    HOMOGLYPH_MAP = {
        // Cyrillic → Latin
        'а': 'a', 'е': 'e', 'о': 'o', 'р': 'p',
        'с': 'c', 'у': 'y', 'х': 'x', 'і': 'i',
        'ј': 'j', 'ѕ': 's',

        // Greek → Latin
        'α': 'a', 'β': 'b', 'ε': 'e', 'ι': 'i',
        'ο': 'o', 'ρ': 'p', 'τ': 't', 'υ': 'y',

        // Mathematical alphanumeric
        '𝐀': 'A', '𝐚': 'a', '𝟎': '0', '𝟏': '1',

        // Fullwidth
        'Ａ': 'A', 'ａ': 'a', '０': '0', '１': '1'
    }

BEGIN
    result ← ""

    FOR EACH char IN text DO
        IF HOMOGLYPH_MAP.has(char) THEN
            result ← result + HOMOGLYPH_MAP.get(char)
        ELSE
            result ← result + char
        END IF
    END FOR

    RETURN result
END

SUBROUTINE: RemoveExcessiveDuplicates
INPUT: text (string)
OUTPUT: deduplicated (string)

CONSTANTS:
    MAX_CONSECUTIVE_DUPLICATES = 2

BEGIN
    IF Length(text) <= 1 THEN
        RETURN text
    END IF

    result ← ""
    currentChar ← text[0]
    count ← 1

    result ← result + currentChar

    FOR i ← 1 TO Length(text) - 1 DO
        char ← text[i]

        IF char == currentChar THEN
            count ← count + 1

            IF count <= MAX_CONSECUTIVE_DUPLICATES THEN
                result ← result + char
            END IF
        ELSE
            currentChar ← char
            count ← 1
            result ← result + char
        END IF
    END FOR

    RETURN result
END
```

### Algorithm 6: Sanitization Strategies

```
ALGORITHM: SanitizeUsername
INPUT: username (string), strategy (string)
OUTPUT: sanitized (string)

STRATEGIES:
    - 'mask': Replace profanity with asterisks
    - 'reject': Return empty string
    - 'replace': Replace with safe alternatives
    - 'suggest': Generate similar safe names

BEGIN
    validationResult ← ValidateUsername(username)

    IF validationResult.isValid THEN
        RETURN username
    END IF

    CASE strategy OF
        'mask':
            RETURN MaskProfanity(username, validationResult.matches)

        'reject':
            RETURN ""

        'replace':
            RETURN ReplaceProfanity(username, validationResult.matches)

        'suggest':
            suggestions ← GenerateSafeSuggestions(username)
            RETURN suggestions[0] // Return best suggestion

        DEFAULT:
            RETURN ""
    END CASE
END

SUBROUTINE: MaskProfanity
INPUT: text (string), matches (Array<Match>)
OUTPUT: masked (string)

BEGIN
    IF Length(matches) == 0 THEN
        RETURN text
    END IF

    result ← Array of characters from text

    FOR EACH match IN matches DO
        // Replace matched region with asterisks
        FOR i ← match.position TO match.position + match.length - 1 DO
            IF i < Length(result) THEN
                result[i] ← '*'
            END IF
        END FOR
    END FOR

    RETURN JoinToString(result)
END

SUBROUTINE: GenerateSafeSuggestions
INPUT: username (string)
OUTPUT: suggestions (Array<string>)

CONSTANTS:
    MAX_SUGGESTIONS = 5

BEGIN
    suggestions ← []

    // Strategy 1: Add random suffix
    FOR i ← 1 TO 3 DO
        randomSuffix ← GenerateRandomNumber(100, 999)
        candidate ← username + ToString(randomSuffix)

        IF ValidateUsername(candidate).isValid THEN
            suggestions.append(candidate)
        END IF
    END FOR

    // Strategy 2: Replace problematic characters
    safeChars ← ['_', 'x', 'X', '0', '1']
    FOR EACH char IN safeChars DO
        candidate ← ReplaceProblematicParts(username, char)

        IF ValidateUsername(candidate).isValid THEN
            suggestions.append(candidate)
        END IF
    END FOR

    // Strategy 3: Use phonetically similar words
    phonetic ← GetPhoneticAlternatives(username)
    FOR EACH alternative IN phonetic DO
        IF ValidateUsername(alternative).isValid THEN
            suggestions.append(alternative)
        END IF

        IF Length(suggestions) >= MAX_SUGGESTIONS THEN
            BREAK
        END IF
    END FOR

    RETURN suggestions.slice(0, MAX_SUGGESTIONS)
END
```

### Algorithm 7: Performance-Optimized Mobile Validation

```
ALGORITHM: ValidateUsernameMobile
INPUT: username (string), language (string)
OUTPUT: ValidationResult

CONSTANTS:
    MOBILE_TIMEOUT_MS = 16 // Target 60 FPS
    QUICK_VALIDATION_LENGTH = 10

BEGIN
    startTime ← GetHighResolutionTime()

    // Fast path for short usernames
    IF Length(username) <= QUICK_VALIDATION_LENGTH THEN
        result ← QuickValidation(username, language)

        elapsedMs ← (GetHighResolutionTime() - startTime) * 1000
        LogMetric("mobile_validation_time", elapsedMs)

        RETURN result
    END IF

    // Progressive validation for longer names
    result ← ProgressiveValidation(username, language, MOBILE_TIMEOUT_MS)

    elapsedMs ← (GetHighResolutionTime() - startTime) * 1000
    LogMetric("mobile_validation_time", elapsedMs)

    RETURN result
END

SUBROUTINE: QuickValidation
INPUT: username (string), language (string)
OUTPUT: ValidationResult

BEGIN
    // Step 1: Basic checks (< 1ms)
    IF NOT IsValidCharacterSet(username) THEN
        RETURN CreateInvalidResult("Invalid characters")
    END IF

    // Step 2: Direct trie lookup (< 5ms)
    blacklistResult ← CheckBlacklist(username, language)
    IF blacklistResult.found THEN
        RETURN CreateRejectionResult(blacklistResult)
    END IF

    // Step 3: Common pattern check (< 5ms)
    IF HasCommonProfanityPattern(username) THEN
        RETURN CreateInvalidResult("Inappropriate content")
    END IF

    RETURN CreateValidResult()
END

SUBROUTINE: ProgressiveValidation
INPUT: username (string), language (string), timeoutMs (float)
OUTPUT: ValidationResult

BEGIN
    startTime ← GetHighResolutionTime()

    // Priority 1: Critical checks (40% of budget)
    criticalBudget ← timeoutMs * 0.4

    IF NOT IsValidCharacterSet(username) THEN
        RETURN CreateInvalidResult("Invalid characters")
    END IF

    IF (GetHighResolutionTime() - startTime) * 1000 > criticalBudget THEN
        RETURN CreateTimeoutResult()
    END IF

    // Priority 2: Blacklist (30% of budget)
    blacklistBudget ← timeoutMs * 0.3
    blacklistResult ← CheckBlacklistWithTimeout(username, language, blacklistBudget)

    IF blacklistResult.found THEN
        RETURN CreateRejectionResult(blacklistResult)
    END IF

    IF (GetHighResolutionTime() - startTime) * 1000 > (criticalBudget + blacklistBudget) THEN
        RETURN CreateTimeoutResult()
    END IF

    // Priority 3: Pattern matching (20% of budget)
    patternBudget ← timeoutMs * 0.2
    patternResult ← CheckPatternsWithTimeout(username, language, patternBudget)

    IF patternResult.found THEN
        RETURN CreateRejectionResult(patternResult)
    END IF

    // Priority 4: Context analysis (10% of budget) - optional
    remainingTime ← timeoutMs - ((GetHighResolutionTime() - startTime) * 1000)

    IF remainingTime > 0 THEN
        tokens ← Tokenize(username)
        contextResult ← AnalyzeContextWithTimeout(username, tokens, language, remainingTime)

        IF contextResult.suspicious THEN
            RETURN CreateWarningResult(contextResult)
        END IF
    END IF

    RETURN CreateValidResult()
END

SUBROUTINE: CheckBlacklistWithTimeout
INPUT: text (string), language (string), timeoutMs (float)
OUTPUT: BlacklistResult

BEGIN
    startTime ← GetHighResolutionTime()
    matches ← []
    maxSeverity ← 0

    text ← ToLowerCase(text)

    FOR i ← 0 TO Length(text) - 1 DO
        // Check timeout
        IF (GetHighResolutionTime() - startTime) * 1000 > timeoutMs THEN
            BREAK
        END IF

        // Abbreviated trie traversal (limit depth)
        node ← profanityTrie.root
        j ← i
        maxDepth ← MIN(20, Length(text) - i)

        WHILE j < i + maxDepth AND node IS NOT NULL DO
            char ← NormalizeCharacter(text[j])

            IF node.children.has(char) THEN
                node ← node.children.get(char)

                IF node.isEndOfWord THEN
                    match ← CreateMatch(text, i, j, node.severity)
                    matches.append(match)
                    maxSeverity ← MAX(maxSeverity, node.severity)
                    BREAK // Stop at first match for performance
                END IF

                j ← j + 1
            ELSE
                BREAK
            END IF
        END WHILE
    END FOR

    RETURN {
        found: Length(matches) > 0,
        matches: matches,
        severity: maxSeverity
    }
END
```

---

## Complexity Analysis

### Time Complexity

| Algorithm | Best Case | Average Case | Worst Case | Notes |
|-----------|-----------|--------------|------------|-------|
| **ValidateUsername** | O(n) | O(n * m) | O(n * m * k) | n = text length, m = max word length, k = variants |
| **CheckBlacklist** | O(1) | O(n * m) | O(n * m * k) | Trie lookup is efficient |
| **CheckPatterns** | O(n) | O(n * p) | O(n * p * r) | p = pattern count, r = regex complexity |
| **AnalyzeContext** | O(t) | O(t * w) | O(t * w * s) | t = token count, w = window size, s = safe word checks |
| **NormalizeText** | O(n) | O(n) | O(n) | Linear scan with Unicode ops |
| **QuickValidation** | O(n) | O(n * m) | O(n * m) | Optimized for short strings |
| **Trie Insert** | O(m) | O(m) | O(m) | m = word length |
| **Trie Search** | O(m) | O(m) | O(m) | Deterministic lookup |

### Space Complexity

| Component | Memory Usage | Notes |
|-----------|--------------|-------|
| **ProfanityTrie** | O(N * M) | N = word count, M = avg word length; ~1.5MB for 10k words |
| **PatternCache** | O(P) | P = pattern count; ~100KB for 100 patterns |
| **UnicodeNormalizer** | O(1) | Static mapping tables; ~50KB |
| **ContextAnalyzer** | O(W * S) | W = window size, S = safe word count; ~200KB |
| **Runtime Stack** | O(D) | D = max recursion depth; typically < 100 bytes |
| **Total** | ~2MB | Acceptable for mobile environments |

### Mobile Performance Targets

```
TARGET METRICS:
    - Validation time: < 16ms (60 FPS)
    - Memory footprint: < 2MB
    - Battery impact: < 0.1% per validation
    - Network calls: 0 (offline-first)

OPTIMIZATION STRATEGIES:
    1. Trie-based lookup: O(m) instead of O(n) hash map
    2. Pattern caching: Avoid regex recompilation
    3. Progressive validation: Early exit on failures
    4. Timeout guards: Prevent UI blocking
    5. Lazy loading: Load language packs on demand
```

---

## Edge Cases

### 1. Unicode and Internationalization

```
EDGE CASE: Mixed Script Input
INPUT: "user名前" (Latin + Japanese)
EXPECTED: Normalize to single script or reject

ALGORITHM MODIFICATION:
    In AnalyzeContext, check HasMixedScripts()
    Allow specific script combinations (e.g., Latin + Numbers)
    Reject unusual combinations (e.g., Cyrillic + Arabic)

EDGE CASE: RTL/LTR Mixing
INPUT: "user‏مستخدم" (LTR + RTL)
EXPECTED: Detect bidirectional text attacks

ALGORITHM MODIFICATION:
    Check for directional override characters
    Validate text rendering direction consistency
```

### 2. Bypass Attempts

```
EDGE CASE: L33t Speak
INPUT: "b4d_w0rd" (substitutes 'a' → '4', 'o' → '0')
EXPECTED: Normalize and detect

ALGORITHM MODIFICATION:
    Apply UnicodeNormalizer.normalize()
    Expand variants in trie traversal
    Use phonetic matching as fallback

EDGE CASE: Character Insertion
INPUT: "b.a.d.w.o.r.d" (dots between characters)
EXPECTED: Strip non-alphabetic and detect

ALGORITHM MODIFICATION:
    Remove non-alphabetic in NormalizeText()
    Check continuous alphabetic sequences

EDGE CASE: Homoglyph Attack
INPUT: "usеr" (Cyrillic 'е' instead of Latin 'e')
EXPECTED: Replace homoglyphs and validate

ALGORITHM MODIFICATION:
    ReplaceHomoglyphs() in normalization
    Maintain comprehensive homoglyph mapping
```

### 3. False Positives

```
EDGE CASE: Legitimate Words
INPUT: "Scunthorpe" (contains substring flagged in naive filters)
EXPECTED: Allow through context analysis

ALGORITHM MODIFICATION:
    Maintain whitelist of safe words
    Use MatchesSafeContext() to verify
    Reduce severity for dictionary words

EDGE CASE: Abbreviations
INPUT: "ASAP", "ASDF" (may contain flagged patterns)
EXPECTED: Recognize common abbreviations

ALGORITHM MODIFICATION:
    Add abbreviation whitelist
    Check against common patterns
    Allow uppercase acronyms
```

### 4. Performance Edge Cases

```
EDGE CASE: Very Long Input
INPUT: username with 1000+ characters
EXPECTED: Reject early without full processing

ALGORITHM MODIFICATION:
    Check MAX_USERNAME_LENGTH before validation
    Early return for invalid length

EDGE CASE: Complex Unicode
INPUT: "🔥🎮👾" (emoji usernames)
EXPECTED: Handle efficiently without crashes

ALGORITHM MODIFICATION:
    Validate character ranges upfront
    Use code point iteration, not byte iteration
    Reject unsupported character ranges

EDGE CASE: Rapid Validation Requests
INPUT: User types quickly, 10+ validations/second
EXPECTED: Debounce and maintain UI responsiveness

ALGORITHM MODIFICATION:
    Implement debouncing in integration layer
    Use progressive validation with timeouts
    Cancel previous validations on new input
```

### 5. Mobile-Specific Edge Cases

```
EDGE CASE: Low-End Devices
SCENARIO: Device with limited CPU/memory
EXPECTED: Graceful degradation, no crashes

ALGORITHM MODIFICATION:
    Detect device capabilities
    Reduce trie depth on low-memory devices
    Skip context analysis on timeout
    Use simplified pattern set

EDGE CASE: Battery Saver Mode
SCENARIO: Device in low-power mode
EXPECTED: Minimal battery impact

ALGORITHM MODIFICATION:
    Reduce validation frequency
    Cache validation results longer
    Skip optional checks (context analysis)

EDGE CASE: Offline Mode
SCENARIO: No network connectivity
EXPECTED: Full functionality offline

ALGORITHM MODIFICATION:
    Bundle blacklist data in app
    No external API calls
    Local-only validation
```

---

## Integration Points

### 1. Name Validation System Integration

```
INTEGRATION: ValidatePlayerName
INPUT: name (string), context (GameContext)
OUTPUT: NameValidationResult

BEGIN
    // Step 1: Length and format validation
    IF NOT ValidateNameFormat(name) THEN
        RETURN CreateFormatError()
    END IF

    // Step 2: Profanity filtering
    profanityResult ← ValidateUsername(name, context.language)

    IF NOT profanityResult.isValid THEN
        // Log moderation event
        LogModerationEvent({
            name: name,
            reason: profanityResult.reason,
            severity: profanityResult.severity,
            userId: context.userId,
            timestamp: GetCurrentTime()
        })

        // Generate suggestions
        suggestions ← GenerateSafeSuggestions(name)

        RETURN {
            valid: false,
            reason: profanityResult.reason,
            suggestions: suggestions
        }
    END IF

    // Step 3: Uniqueness check (separate system)
    IF NOT CheckUniqueness(name) THEN
        RETURN CreateDuplicateError()
    END IF

    RETURN {
        valid: true,
        reason: "Name accepted",
        sanitized: name
    }
END
```

### 2. Real-Time Input Validation

```
INTEGRATION: OnNameInputChange
INPUT: currentInput (string), previousInput (string)
OUTPUT: UIFeedback

PURPOSE: Provide immediate feedback as user types

BEGIN
    // Debounce rapid input changes
    IF Length(currentInput) - Length(previousInput) == 1 THEN
        // Single character added, use quick validation
        IF Length(currentInput) < 3 THEN
            RETURN {
                valid: null,
                message: "Keep typing...",
                color: "neutral"
            }
        END IF

        result ← QuickValidation(currentInput)
    ELSE
        // Multiple characters changed, use full validation
        result ← ValidateUsernameMobile(currentInput)
    END IF

    // Translate result to UI feedback
    IF result.isValid THEN
        RETURN {
            valid: true,
            message: "✓ Name available",
            color: "green"
        }
    ELSE
        RETURN {
            valid: false,
            message: "✗ " + result.reason,
            color: "red",
            suggestions: result.suggestions
        }
    END IF
END
```

### 3. Multi-Language Support

```
INTEGRATION: LoadLanguagePack
INPUT: languageCode (string)
OUTPUT: LanguagePack

STRUCTURE LanguagePack:
    blacklist: Array<string>
    patterns: Array<PatternDef>
    safeWords: Array<string>
    homoglyphs: Map<string, string>

BEGIN
    // Check cache first
    cached ← languagePackCache.get(languageCode)

    IF cached IS NOT NULL THEN
        RETURN cached
    END IF

    // Load from bundled resources
    packData ← LoadResource("profanity/" + languageCode + ".json")

    IF packData IS NULL THEN
        // Fallback to English
        packData ← LoadResource("profanity/en.json")
    END IF

    // Build trie from blacklist
    trie ← CreateProfanityTrie()
    FOR EACH word IN packData.blacklist DO
        trie.insert(word, word.severity, languageCode)
    END FOR

    // Compile patterns
    compiledPatterns ← []
    FOR EACH pattern IN packData.patterns DO
        compiled ← CompileRegex(pattern.regex)
        compiledPatterns.append({
            pattern: compiled,
            severity: pattern.severity
        })
    END FOR

    // Create language pack
    pack ← {
        blacklist: trie,
        patterns: compiledPatterns,
        safeWords: CreateSafeWordMap(packData.safeWords),
        homoglyphs: packData.homoglyphs
    }

    // Cache for future use
    languagePackCache.set(languageCode, pack)

    RETURN pack
END
```

### 4. Moderation and Logging

```
INTEGRATION: LogModerationEvent
INPUT: event (ModerationEvent)
OUTPUT: void

PURPOSE: Track profanity filter effectiveness and patterns

STRUCTURE ModerationEvent:
    userId: string
    username: string
    reason: string
    severity: integer
    timestamp: timestamp
    language: string
    deviceInfo: object

BEGIN
    // Sanitize event for logging (remove PII if needed)
    sanitizedEvent ← {
        userId: Hash(event.userId),
        usernameLength: Length(event.username),
        firstChar: event.username[0],
        reason: event.reason,
        severity: event.severity,
        timestamp: event.timestamp,
        language: event.language,
        deviceType: event.deviceInfo.type
    }

    // Log to analytics
    AnalyticsService.logEvent("profanity_filter_trigger", sanitizedEvent)

    // Update metrics
    IncrementCounter("profanity_filter_blocks")
    IncrementCounter("severity_" + ToString(event.severity))
    IncrementCounter("language_" + event.language)

    // Flag high-severity or repeat offenders
    IF event.severity >= 4 THEN
        FlagForManualReview(event)
    END IF

    userHistory ← GetUserModerationHistory(event.userId)
    IF Length(userHistory) >= 3 THEN
        FlagAsRepeatOffender(event.userId)
    END IF
END
```

### 5. Performance Monitoring

```
INTEGRATION: MonitorValidationPerformance
INPUT: validationDuration (float), username (string)
OUTPUT: void

CONSTANTS:
    PERFORMANCE_THRESHOLD_MS = 16
    SLOW_VALIDATION_THRESHOLD_MS = 50

BEGIN
    // Log performance metric
    LogMetric("validation_duration_ms", validationDuration)

    // Check for performance issues
    IF validationDuration > SLOW_VALIDATION_THRESHOLD_MS THEN
        // Log slow validation for investigation
        LogWarning("Slow profanity validation", {
            duration: validationDuration,
            usernameLength: Length(username),
            threshold: SLOW_VALIDATION_THRESHOLD_MS
        })

        // Analyze cause
        PerformanceDebugger.analyzeSlowValidation({
            username: username,
            duration: validationDuration,
            trieSize: profanityTrie.wordCount,
            patternCount: patternCache.size
        })
    END IF

    // Update performance histogram
    histogram ← GetOrCreateHistogram("validation_performance")
    histogram.record(validationDuration)

    // Calculate percentiles for monitoring
    p50 ← histogram.getPercentile(50)
    p95 ← histogram.getPercentile(95)
    p99 ← histogram.getPercentile(99)

    // Alert if p95 exceeds threshold
    IF p95 > PERFORMANCE_THRESHOLD_MS THEN
        AlertTeam("Profanity filter p95 latency exceeded", {
            p50: p50,
            p95: p95,
            p99: p99,
            threshold: PERFORMANCE_THRESHOLD_MS
        })
    END IF
END
```

---

## Implementation Notes

### Critical Requirements

1. **Performance**: Must complete validation in < 16ms on mid-range mobile devices
2. **Memory**: Total footprint must be < 2MB including all language packs
3. **Accuracy**: False positive rate < 1%, false negative rate < 5%
4. **Offline**: Must work completely offline with bundled data
5. **Unicode**: Full Unicode support for international characters
6. **Extensibility**: Easy to add new words/patterns without code changes

### Recommended Optimizations

1. **Trie Optimization**: Use compressed trie (PATRICIA trie) to reduce memory
2. **Pattern Compilation**: Pre-compile all regex patterns at initialization
3. **Lazy Loading**: Load language packs on demand, not at startup
4. **Cache Strategy**: Implement LRU cache for validation results
5. **WASM/Native**: Consider WebAssembly or native code for hot paths
6. **Profiling**: Regular profiling on actual mobile devices

### Testing Strategy

1. **Unit Tests**: Test each algorithm independently
2. **Integration Tests**: Test full validation flow
3. **Performance Tests**: Benchmark on target devices
4. **Fuzz Testing**: Test with random/malicious inputs
5. **False Positive Testing**: Verify legitimate names pass
6. **Bypass Testing**: Attempt to bypass filters
7. **Internationalization Testing**: Test all supported languages

### Maintenance Considerations

1. **Blacklist Updates**: Plan for regular blacklist updates
2. **Pattern Evolution**: Track new bypass techniques
3. **Performance Monitoring**: Continuous monitoring in production
4. **False Positive Feedback**: Mechanism to report false positives
5. **Language Expansion**: Easy addition of new languages
6. **Version Control**: Track blacklist versions for auditing

---

**Document End**

*This pseudocode specification provides a complete algorithmic foundation for implementing a production-ready profanity filter system for Asteroids Royale 3D.*
