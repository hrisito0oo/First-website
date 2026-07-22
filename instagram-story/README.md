# HYROX Story — Instagram overlay

A 1080×1920 Instagram Story generated from a gym mirror-selfie, styled like a
HYROX race scorecard.

![preview](hyrox-story.jpg)

## Design

- **Layout:** copy lives in the top third and bottom third; the figure in the
  center stays clear.
- **Type:** [Anton](https://fonts.google.com/specimen/Anton) for the big
  condensed headlines/numbers, [Barlow
  Condensed](https://fonts.google.com/specimen/Barlow+Condensed) for labels,
  [Oswald](https://fonts.google.com/specimen/Oswald) for the Cyrillic brand
  line — all SIL Open Font License, bundled in `fonts/`.
- **Palette:** white + `#F2C200` yellow (matched to the 100 ТОНА ФИТНЕС logo),
  black outlines/shadows for legibility over the busy gym background.
- **Scorecard block:** yellow result header, `FINISHER` tag, big finish time,
  and a three-column stat row.

## Files

| file | what |
|------|------|
| `hyrox-story.jpg` | the finished 1080×1920 story |
| `source-upright.jpg` | orientation-corrected base photo |
| `make_story.py` | the generator |
| `fonts/` | the bundled OFL fonts |

## Edit the copy / numbers

The headline, date, finish time and stats are **placeholders**. Open
`make_story.py`, edit the `CFG` dict near the top, and re-run:

```python
CFG = dict(
    eyebrow  = "SESSION LOG  ·  22 JUL 2026",
    title    = "HYROX",
    subtitle = "SIMULATION",
    time_val = "1:12:45",
    stats    = [("RUN", "8.0 KM"), ("STATIONS", "8 / 8"), ("AVG HR", "162")],
    ...
)
```

```bash
pip install Pillow
python3 make_story.py      # writes hyrox-story.jpg
```
