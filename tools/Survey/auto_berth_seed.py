"""Turn a bounded live pontoon sample into the normal private berth review."""
import math
import re

from native_seed import DLC, NUM, STOCK
from pier_candidate import pier_layout, v
from merchant_candidate import merchant
from harvest_candidate import ID, WICKSPRAT

FIELDS="pierX pierZ boatX boatZ dockX dockZ berthX berthZ fishX fishZ waterY"
ROW=re.compile(r"\[Drowned Ledger\] Auto berth seed v3: (pontoon=[A-Za-z0-9_.-]{1,80}) "+
               " ".join(k+"="+NUM for k in FIELDS.split())+
               rf" speaker=([A-Za-z0-9_.-]{{1,80}}) stock={STOCK}; copied-save trial only\.$")


def read_auto_seed(log):
    latest=log.rfind(DLC)
    if latest<0 or "Survey inactive." in log[latest:]:
        raise ValueError("No latest all-DLC session for a pontoon sample.")
    rows=[m for line in log[latest:].splitlines() if (m:=ROW.search(line))]
    if len(rows)!=1 or not rows[0][1].startswith("pontoon=dock.pontoon-"):
        raise ValueError("Expected exactly one automatic stock pontoon candidate.")
    _,px,pz,bx,bz,x,z,sx,sz,fx,fz,y,speaker,stock=rows[0].groups()
    px,pz,bx,bz,x,z,sx,sz,fx,fz,y=map(float,(px,pz,bx,bz,x,z,sx,sz,fx,fz,y))
    length=math.hypot(bx-px,bz-pz)
    items=stock.split(",")
    if not .48<=length<=14.02 or abs(y)>50 or len(set(items))!=len(items) or any(
        abs(a)>4900 for a in (px,pz,bx,bz,x,z,sx,sz,fx,fz)
    ):
        raise ValueError("Invalid live pontoon anchor or stock.")
    direction=math.atan2(bz-pz,bx-px)
    radius=math.hypot(x-bx,z-bz)
    if not any(abs(radius-r)<.025 for r in (23,32,41)):
        raise ValueError("Candidate is not on a permitted radius.")
    angle=math.atan2(z-bz,x-bx)
    turned=math.degrees(math.atan2(math.sin(angle-direction),math.cos(angle-direction)))
    # Decimal logging adds more angular uncertainty for short pontoon arms.
    tolerance=math.degrees(math.asin(.028/length))+.05
    if (any(abs(turned-t)<tolerance for t in (35,-35,55,-55)) and
        math.dist((sx,sz),(x+5*math.cos(angle),z+5*math.sin(angle)))<=.025):
        sign=1 if turned>0 else -1
        if math.dist((fx,fz),(sx-10*sign*math.sin(angle),sz+10*sign*math.cos(angle)))<=.03:
            yaw=math.degrees(math.atan2(-(sz-z),sx-x))-90
            return (x,z),(sx,sz),(fx,fz),y,yaw,speaker,items
    raise ValueError("Measured geometry does not match the bounded pontoon search.")


def measured_auto_candidate(log):
    dock,slot,fish,water,yaw,speaker,stock=read_auto_seed(log)
    harvest={"id":ID,"runtimeData":{"location":v(fish[0],water,fish[1]),
        "harvestableParticlePrefab":"MediumRoundFishParticles",
        "items":[WICKSPRAT],"nightItems":[WICKSPRAT],"startStock":2,"maxStock":2,
        "doesRestock":False,"usesTimeSpecificStock":False}}
    review=pier_layout(log,dock,water,yaw,"last-light",True,5.,dock,harvest)
    review.pop("terrainPreview")
    review["measuredSeed"]="auto-pontoon-v3"
    review["notVerified"].extend(("continuous swept hull","landmass placement","boundary"))
    return merchant(review,speaker,stock)
