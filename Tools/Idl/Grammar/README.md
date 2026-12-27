# WebIDL grammar

`WebIdlGrammar.txt` is the complete WebIDL grammar — 117 productions, 429 lines — extracted from the
spec source. It is reference material for the parser, not an input to the build.

## Why it is extracted rather than linked

§10 of the published document renders empty from the source: it is a Bikeshed placeholder,
`<div grammar-fill-with="index">`, and a script in the page assembles it at runtime from the 117
`<pre class="grammar" id="prod-…">` blocks scattered through the prose. Fetching the rendered page
gets you the grammar only if you run the script; fetching the source gets you the blocks but not the
section. So the grammar has to be reassembled either way.

## Provenance

- Source: `https://raw.githubusercontent.com/whatwg/webidl/main/index.bs`
- Fetched: 2026-08-09
- `sha256(index.bs)`: `d571871f07a5c992d354d985a02361a9e005bec0748213a66beaee3d10202ced`
- The spec metadata block carries `LATESTRD: 2026-03`. Web IDL is a Living Standard with no version
  number, so the hash above is the only precise identifier.

## Refreshing it

```
curl -sL https://raw.githubusercontent.com/whatwg/webidl/main/index.bs -o index.bs

awk '/<pre class="grammar"/,/<\/pre>/' index.bs \
    | sed "s|<[^>]*>||g" \
    | sed "s|&lt;|<|g; s|&gt;|>|g; s|&amp;|\&|g; s|&quot;|\"|g" \
    | grep -v "^$" \
    > WebIdlGrammar.txt
```

Then update the fetch date and hash above. The block-order traversal of the source happens to match
the order §10 presents, so no sorting step is needed.

## Two facts about the grammar that shape the parser

**It is LL(1)**, stated at source lines 15395 and 15475. Single-token lookahead, recursive descent,
no backtracking, no parser generator.

**Keywords are legal in name positions.** `ArgumentNameKeyword` lists 24 of them, and `AttributeName`
and `OperationName` admit more. A parser that rejects keywords where an identifier is expected will
reject valid IDL.
