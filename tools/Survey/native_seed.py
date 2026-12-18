"""Validate a single F3 capture for the private, measured Last Light berth."""
import math
import re

from market_candidate import SPEAKER_ID
from merchant_candidate import merchant
from pier_candidate import pier_layout, v
from harvest_candidate import ID, WICKSPRAT

DLC = "[Drowned Ledger] All three gameplay DLC entitlements verified."
BEGIN = "[Drowned Ledger] Berth sounding started."
NUM = r"([-+]?\d{1,6}\.\d{2})"
STOCK = r"([A-Za-z0-9_.-]{1,80}(?:,[A-Za-z0-9_.-]{1,80}){0,3})"
ROW = re.compile(rf"\[Drowned Ledger\] Berth seed v2: centerX={NUM} centerZ={NUM} "
                 rf"dockX={NUM} dockZ={NUM} berthX={NUM} berthZ={NUM} fishX={NUM} fishZ={NUM} "
                 rf"waterY={NUM} minDepth=([0-9]+\.[0-9]{{3}}) probes=24 "
                 rf"speaker=([A-Za-z0-9_.-]{{1,80}}) stock={STOCK}; copied-save trial only\.$")


def read_seed(text):
    latest = text.rfind(DLC)
    if latest < 0 or "Survey inactive." in text[latest:]:
        raise ValueError("No latest session with all three DLCs verified.")
    begin = text.rfind(BEGIN,latest)
    if begin < 0:
        raise ValueError("No measured Last Light sample in the latest session.")
    samples = [m for row in text[begin:].splitlines() if (m:=ROW.search(row))]
    if len(samples) != 1:
        raise ValueError("The latest approach did not produce one clear berth and merchant sample.")
    m, = samples
    cx,cz,x,z,bx,bz,fx,fz,y,depth = map(float,m.groups()[:10])
    speaker = m[11]
    stock = m[12].split(",")
    if (not all(math.isfinite(n) for n in (cx,cz,x,z,bx,bz,fx,fz,y,depth)) or
        any(math.dist(actual,wanted) > .025 for actual,wanted in (
            ((cx,cz),(-930,-150)), ((x,z),(cx,cz-7.8)),
            ((bx,bz),(x,z-4.0)), ((fx,fz),(bx+19,bz-10)))) or
        abs(y) > 50 or depth <= 0 or len(stock) != len(set(stock)) or not SPEAKER_ID.fullmatch(speaker)):
        raise ValueError("Measured berth, fishing spot or stock does not match the Last Light pilot.")
    return (cx,cz),(x,z),(bx,bz),(fx,fz),y,speaker,stock


def measured_candidate(text):
    center,dock,_,fish,water,speaker,stock = read_seed(text)
    harvest = {"id": ID, "runtimeData": {
        "location":v(fish[0],water,fish[1]),
        "harvestableParticlePrefab":"MediumRoundFishParticles",
        "items":[WICKSPRAT], "nightItems":[WICKSPRAT],
        "startStock":2, "maxStock":2, "doesRestock":False,
        "usesTimeSpecificStock":False,
    }}
    review = pier_layout(text, center, water, 0, "last-light", True, 4.,
                         dock, harvest)
    review["measuredSeed"] = "one-approach-v2"
    review["notVerified"].append("continuity beyond the native probes")
    return merchant(review,speaker,stock)
