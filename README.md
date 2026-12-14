# AI video processing pipeline - experiments

Prototypes for taking a video apart and putting it back together. Not a packaged product: no CLI, and the paths in the scripts are hardcoded.

## What is here

| File | What it does |
|---|---|
| `sitcom_tracker.py` | Reframes a landscape clip to 9:16: cuts a time range with ffmpeg, detects faces with MediaPipe, detects scene cuts by frame differencing, keeps the crop centred on the group (adds 25% padding when two or more faces are present), then reassembles at 1080x1920 with the original audio |
| `download_video.py` | fetch a clip for processing |
| `test_face.py`, `test_face_dnn.py`, `test_face_mediapipe.py` | face detection approaches compared |
| `test_gemini.py` | Gemini API call experiment |
| `test_whisper.py` | transcription experiment |
| `test_download.py` | download check |

Voice anonymisation and transcription were explored here as well.

## Status

Experiments only. Expects `ffmpeg` on PATH and `input.mp4` style fixtures that are not in the repo.