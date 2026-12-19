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
               rf" speaker=([A-Za-z0-9_.-]{{1,80}}) stock={STOCK}(?: bend=(1|-1))?; copied-save trial only\.$")


def _validated_seed(log):
    latest=log.rfind(DLC)
    if latest<0 or "Survey inactive." in log[latest:]:
        raise ValueError("No latest all-DLC session for a pontoon sample.")
    rows=[m for line in log[latest:].splitlines() if (m:=ROW.search(line))]
    if len(rows)!=1 or not rows[0][1].startswith("pontoon=dock.pontoon-"):
        raise ValueError("Expected exactly one automatic stock pontoon candidate.")
    pontoon,px,pz,bx,bz,x,z,sx,sz,fx,fz,y,speaker,stock,bend=rows[0].groups()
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
            native=((x,z),(sx,sz),(fx,fz),y,yaw,speaker,items)
            if bend is None:
                return native,None
            direction=(math.cos(angle),math.sin(angle))
            side=(-direction[1], direction[0])
            turn=14*int(bend)
            start=(bx+7*direction[0],bz+7*direction[1])
            entrance=(sx+10*direction[0],sz+10*direction[1])
            start_turn=(start[0]+turn*side[0],start[1]+turn*side[1])
            last_turn=(entrance[0]+turn*side[0],entrance[1]+turn*side[1])
            points=(start,start_turn,last_turn,entrance,(sx,sz))
            plan={
                "status": "measured-water-corridor-not-sailed",
                "fromPontoon": pontoon.removeprefix("pontoon="),
                "waypoints": [dict(label=label, worldX=round(point[0],2), worldZ=round(point[1],2))
                              for label,point in zip(("outside-stock-slot","seaward-turn","island-bypass","last-light-entrance","last-light-berth"),points)],
                "distanceFromOpenWater": round(sum(math.dist(a,b) for a,b in zip(points,points[1:])),2),
                "notVerified": ["departure from native dock", "world boundary", "actual hull clearance", "native docking"],
            }
            return native,plan
    raise ValueError("Measured geometry does not match the bounded pontoon search.")


def read_auto_seed(log):
    return _validated_seed(log)[0]


def measured_auto_candidate(log, require_passage=False):
    native, passage=_validated_seed(log)
    if require_passage and passage is None:
        raise ValueError("No measured bypass passage for this pontoon candidate.")
    dock,slot,fish,water,yaw,speaker,stock=native
    harvest={"id":ID,"runtimeData":{"location":v(fish[0],water,fish[1]),
        "harvestableParticlePrefab":"MediumRoundFishParticles",
        "items":[WICKSPRAT],"nightItems":[WICKSPRAT],"startStock":2,"maxStock":2,
        "doesRestock":False,"usesTimeSpecificStock":False}}
    review=pier_layout(log,dock,water,yaw,"last-light",True,5.,dock,harvest)
    review.pop("terrainPreview")
    review["measuredSeed"]="auto-pontoon-v3"
    if passage is not None:
        review["approach"]=passage
    review["notVerified"].extend(("continuous swept hull","landmass placement","boundary"))
    return merchant(review,speaker,stock)
