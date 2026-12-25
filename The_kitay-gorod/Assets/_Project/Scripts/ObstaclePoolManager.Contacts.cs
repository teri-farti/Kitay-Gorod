using System.Collections.Generic;
using UnityEngine;

public partial class ObstaclePoolManager
{
    // Traffic follows scripted routes. Resolve contact in the road plane
    // before applying a pose, so physics and steering never fight each other.
    struct Body
    {
        public Vector2 center;
        public readonly Vector2 forward, right, half;
        public Body(Vector2 position,float yaw,Vector2 extent)
        {
            center=position;
            half=extent;
            float angle=yaw*Mathf.Deg2Rad;
            forward=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            right=new Vector2(forward.y,-forward.x);
        }

        public float Radius(Vector2 axis) =>
            half.x*Mathf.Abs(Vector2.Dot(right,axis))+half.y*Mathf.Abs(Vector2.Dot(forward,axis));

        bool Test(Body other,Vector2 axis,ref float depth,ref Vector2 normal)
        {
            float distance=Vector2.Dot(center-other.center,axis);
            float overlap=Radius(axis)+other.Radius(axis)-Mathf.Abs(distance);
            if(overlap<=0) return false;
            if(overlap<depth)
            {
                depth=overlap;
                normal=distance<0 ? -axis : axis;
            }
            return true;
        }

        public bool Contact(Body other,out float depth,out Vector2 normal)
        {
            depth=float.MaxValue;
            normal=Vector2.zero;
            return (center-other.center).sqrMagnitude<36 &&
                Test(other,right,ref depth,ref normal) && Test(other,forward,ref depth,ref normal) &&
                Test(other,other.right,ref depth,ref normal) && Test(other,other.forward,ref depth,ref normal);
        }
    }

    readonly List<int> moving=new();
    readonly ObstacleSlotData preview=new();
    TrafficNetwork.Traveller cursor=new();
    readonly RaycastHit[] pushHits=new RaycastHit[12];

    // Reserve the crossing from the stop line through the end of the
    // curve. A car already inside must be able to leave even with a
    // longer queue on an incoming lane. Ownership follows the active
    // traveller automatically through pooling, rerouting and despawning.
    bool CanEnter(int id,TrafficNetwork.Traveller turn)
    {
        if(!turn.HasCrossing) return true;
        var exit=turn.Exit;
        var direction=turn.ExitDirection;
        var side=new Vector2(direction.y,-direction.x);
        foreach (var other in moving)
        {
            if(other==id || allSlots[other].type!="car") continue;
            var car=travellers[other];
            if(turn.SameJunction(car))
            {
                if(car.InJunction) return false;
                if(activeObstacles[other].queued>0 && (!activeObstacles.TryGetValue(id,out var self) ||
                   activeObstacles[other].queued>self.queued)) return false;
            }
            // Do not enter a blocked exit lane.
            var delta=activeObstacles[other].shape.center-exit;
            if(delta.sqrMagnitude<30 && Mathf.Abs(Vector2.Dot(delta,side))<2.1f &&
                Vector2.Dot(delta,direction)>-2.4f) return false;
        }
        return true;
    }

    bool Clear(int id,Body candidate)
    {
        foreach(int other in moving)
        {
            if(other==id) continue;
            var slot=allSlots[other];
            if(Mathf.Abs(slot.x-candidate.center.x)>10 || Mathf.Abs(slot.z-candidate.center.y)>10) continue;
            var occupant=activeObstacles[other].shape;
            if(candidate.Contact(occupant,out _,out _)) return false;
        }
        return true;
    }

    // A speed target based on free stopping distance gives the vehicle
    // time to slow down before the crossing, including at a low frame rate.
    float PlanSpeed(int id,PooledEntry entry,bool car,float cruise,float dt)
    {
        var shape=entry.shape;
        float brake=car ? 4.8f : 2.4f;
        float speed=entry.speed;
        float cap=car ? Mathf.Min(12f,cruise) : cruise;
        float range=speed*speed/(2*brake)+speed*.7f+(car ? 8 : 2);
        var turn=travellers[id];
        if(car && turn.HasCrossing)
        {
            float line=turn.StopDistance;
            if(line<range+3)
            {
                bool blocked=!turn.InJunction && !CanEnter(id,turn);
                if(blocked && line<.65f) entry.queued+=dt;
                // Approach at urban crossing speed even while another
                // vehicle is just about to take priority.
                float limit=blocked ? 0 : turn.TurnSpeed;
                if(!blocked && !turn.InJunction)
                {
                    foreach (var other in moving)
                    {
                        if(other==id || allSlots[other].type!="car") continue;
                        var approach=travellers[other];
                        if(turn.SameJunction(approach) && approach.StopDistance<line)
                        {
                            limit=2.2f;
                            break;
                        }
                    }
                }
                cap=Mathf.Min(cap,Mathf.Sqrt(limit*limit+2*brake*Mathf.Max(0,line-.18f)));
            }
        }
        foreach(int other in moving)
        {
            if(other==id) continue;
            var target=activeObstacles[other];
            var delta=target.shape.center-shape.center;
            if(delta.sqrMagnitude>range*range) continue;
            float ahead=Vector2.Dot(delta,shape.forward);
            if(ahead<=0) continue;
            float across=Vector2.Dot(delta,shape.right);
            bool vehicle=allSlots[other].type=="car";
            float aligned=Vector2.Dot(shape.forward,target.shape.forward);
            float gap=ahead-shape.half.y-target.shape.Radius(shape.forward);
            float following=0;
            if(vehicle==car)
            {
                if(aligned<.62f || Mathf.Abs(across)>(car ? 1.8f : .52f)) continue;
                following=target.speed*aligned;
                gap-=car ? 1.05f+speed*.32f : .34f+speed*.18f;
            }
            else if(car)
            {
                // Yield only to a person in the lane or moving across it.
                float lateral=Vector2.Dot(shape.right,target.shape.forward)*target.speed;
                float forecast=across+lateral*Mathf.Clamp(gap/Mathf.Max(speed,3),0,1.35f);
                if(Mathf.Abs(across)>1.34f && Mathf.Abs(forecast)>1.42f && across*forecast>0) continue;
                // Once the nose is past the kerb, people waiting beside
                // the car must not hold that same car in the crossing.
                float clearance=shape.half.x+target.shape.Radius(shape.right);
                if(gap<.15f && Mathf.Abs(across)>=clearance) continue;
                if(target.speed<.25f && Mathf.Abs(across)>clearance) continue;
                gap-=1.1f;
            }
            else
            {
                if(Mathf.Abs(across)>target.shape.Radius(shape.right)+.28f) continue;
                // Let an existing crossing clear in front of a stopped
                // vehicle, but keep the waiting crowd out of a moving lane.
                if(target.speed<.6f) continue;
                gap-=.38f;
            }
            float allowed=Mathf.Sqrt(following*following+2*brake*Mathf.Max(0,gap));
            if(car && !vehicle && turn.InJunction && target.speed<.35f)
                allowed=Mathf.Max(.85f,allowed);
            cap=Mathf.Min(cap,allowed);
        }
        float rate=cap<speed ? brake*1.25f : car ? 3f : 1.8f;
        return Mathf.MoveTowards(speed,cap,dt*rate);
    }

    float AdvanceVisible(int id,PooledEntry entry,float speed,float dt)
    {
        entry.stagger=Mathf.Max(0,entry.stagger-dt);
        entry.wait=Mathf.Max(0,entry.wait-dt);
        entry.detour=Mathf.Max(0,entry.detour-dt);
        if(entry.impulse.sqrMagnitude>.001f)
        {
            entry.speed=0;
            const float drag=3.85f;
            float decay=Mathf.Exp(-drag*dt);
            if(!PushPerson(id,entry,entry.impulse*((1-decay)/drag)))
            {
                entry.stagger=0;
                entry.impulse=Vector2.zero;
            }
            entry.impulse*=decay;
            if(entry.stagger<=0) entry.impulse=Vector2.zero;
            return 0;
        }
        if(entry.wait>0) { entry.speed=0; return 0; }
        var slot=allSlots[id];
        bool car=slot.type=="car";
        entry.speed=PlanSpeed(id,entry,car,speed,dt);
        float moved=0;
        float distance=entry.speed*dt;
        if(!car)
        {
            var before=entry.shape.center;
            if(SteerWalker(id,entry,dt) || (entry.speed<.32f &&
               (PassVehicle(id,entry,dt) || Sidestep(id,entry,dt,false))))
                return Vector2.Distance(before,entry.shape.center);
        }
        while(distance>0)
        {
            float step=Mathf.Min(.32f,distance);
            cursor.CopyFrom(travellers[id]);
            cursor.Advance(preview,step);
            var proposed=new Body(new Vector2(preview.x,preview.z)+entry.displacement,preview.rotY,entry.shape.half);
            if(car && cursor.InJunction && !travellers[id].InJunction && !CanEnter(id,cursor))
            {
                entry.speed=0;
                entry.queued+=dt;
                break;
            }
            if(!Clear(id,proposed) || (!car && !Fits(proposed.center)))
            {
                entry.speed=0;
                if(!car && !PassVehicle(id,entry,dt)) Sidestep(id,entry,dt,false);
                break;
            }
            if (cursor.InJunction || !car) entry.queued=0;
            (cursor,travellers[id])=(travellers[id],cursor);
            entry.shape=proposed;
            slot.x=preview.x;slot.z=preview.z;slot.rotY=preview.rotY;
            moved+=step;
            distance-=step;
            // Do not advance past the point of impact in a long frame.
            if(TouchesRider(proposed)) break;
        }
        return moved;
    }

    bool TouchesRider(Body other)
    {
        var p=player.position;
        return p.y>=-.5f && p.y<=3 && ScooterContact(
            new Body(new Vector2(p.x,p.z),player.eulerAngles.y,ScooterHalf),other,out _,out _);
    }

    static readonly Vector2 ScooterHalf=new(.275f,.92f);

    // Capsule in plan view. Check the nearest corner against each rounded
    // end so the wheels can slip past a bumper.
    static bool ScooterContact(Body rider,Body other,out float depth,out Vector2 normal)
    {
        if(!rider.Contact(other,out depth,out normal)) return false;
        float radius=rider.half.x;
        float spine=Mathf.Max(0,rider.half.y-radius);
        Vector2 delta=rider.center-other.center;
        for(int sign=-1;sign<=1;sign+=2)
        {
            Vector2 end=delta+rider.forward*(sign*spine);
            Vector2 axis=end-other.right*Mathf.Clamp(Vector2.Dot(end,other.right),-other.half.x,other.half.x)
                -other.forward*Mathf.Clamp(Vector2.Dot(end,other.forward),-other.half.y,other.half.y);
            if(axis.sqrMagnitude<1e-8f) continue;
            axis.Normalize();
            float d=Vector2.Dot(delta,axis);
            float overlap=radius+spine*Mathf.Abs(Vector2.Dot(rider.forward,axis))+
                other.half.x*Mathf.Abs(Vector2.Dot(other.right,axis))+
                other.half.y*Mathf.Abs(Vector2.Dot(other.forward,axis))-Mathf.Abs(d);
            if(overlap<=0) return false;
            if(overlap<depth) { depth=overlap; normal=d<0 ? -axis : axis; }
        }
        return true;
    }

    // Cover both pavement and road heights at the kerb. A ground ray
    // can change height after the step without changing the safety test.
    readonly Collider[] solids=new Collider[16];
    const float WalkRadius=.31f;

    bool Fits(Vector2 point)
    {
        var foot=new Vector3(point.x,0,point.y);
        int n=Physics.OverlapCapsuleNonAlloc(foot+Vector3.up*.91f,foot+Vector3.up*2.03f,
            WalkRadius,solids,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
            if(!solids[i].transform.IsChildOf(player)) return false;
        return n<solids.Length;
    }

    float FreeStep(Vector2 from,Vector2 delta)
    {
        float length=delta.magnitude;
        if(length<.00001f) return 0;
        var foot=new Vector3(from.x,0,from.y);
        var dir=new Vector3(delta.x,0,delta.y)/length;
        int n=Physics.CapsuleCastNonAlloc(foot+Vector3.up*.91f,foot+Vector3.up*2.03f,
            WalkRadius,dir,pushHits,length+.012f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var hit=pushHits[i];
            if(hit.collider.transform.IsChildOf(player)) continue;
            length=Mathf.Min(length,Mathf.Max(0,hit.distance-.012f));
        }
        return length;
    }

    bool PassVehicle(int id,PooledEntry entry,float dt)
    {
        foreach(var other in moving)
        {
            if(allSlots[other].type!="car") continue;
            var car=activeObstacles[other].shape;
            var test=entry.shape;
            test.center+=test.forward*.32f;
            if(!test.Contact(car,out _,out _)) continue;
            var offset=entry.shape.center-car.center;
            float x=Vector2.Dot(offset,car.right), z=Vector2.Dot(offset,car.forward);
            bool beside=Mathf.Abs(x)-car.half.x>Mathf.Abs(z)-car.half.y;
            var outward=beside ? car.right*Mathf.Sign(x) : car.forward*Mathf.Sign(z);
            var tangent=beside ? -car.forward : car.right*Mathf.Sign(x);
            entry.detour=1.35f;
            float step=Mathf.Min(.18f,dt*1.6f);
            return PushPerson(id,entry,(tangent+outward*.45f)*step) ||
                   PushPerson(id,entry,outward*step) || PushPerson(id,entry,-tangent*step);
        }
        return false;
    }

    bool Sidestep(int id,PooledEntry entry,float dt,bool facade)
    {
        var shape=entry.shape;
        if(entry.passSide==0) entry.passSide=facade ? -1 : (id%2==0 ? 1 : -1);
        for(int attempt=0;attempt<2;attempt++)
        {
            var side=shape.right*entry.passSide;
            var target=shape;
            target.center+=side*.55f;
            float limit=facade ? 3.8f : 1.65f;
            if(Vector2.Dot(entry.displacement,side)<limit &&
                FreeStep(shape.center,side*.26f)>.18f &&
                Clear(id,target) && !TouchesRider(target) &&
                PushPerson(id,entry,side*Mathf.Min(.18f,dt*1.6f)))
            {
                entry.detour=facade ? 1.1f : .84f;
                return true;
            }
            entry.passSide=-entry.passSide;
        }
        return false;
    }

    // Look beyond the next step so a recessed doorway or a gap between
    // two walls cannot lure a walker off the pavement. Prefer the kerb
    // side if both directions fit, and retain the choice around corners.
    bool SteerWalker(int id,PooledEntry entry,float dt)
    {
        var shape=entry.shape;
        var look=shape.forward*1.35f;
        bool wall=FreeStep(shape.center,look)<1.32f;
        if(wall)
        {
            // Check the whole L-shaped path. A clear destination
            // beyond a lamp is useless if the post blocks the first leg.
            for(int i=1;i<=12;i++)
            {
                float sign=i%2==1 ? -1 : 1;
                float reach=.36f*((i+1)/2);
                var off=shape.right*(sign*reach);
                if(FreeStep(shape.center,off)<reach-.005f || !Fits(shape.center+off) ||
                   FreeStep(shape.center+off,look)<1.32f) continue;
                entry.passSide=sign;
                break;
            }
            if(Sidestep(id,entry,dt,true)) return true;
        }
        if(entry.detour==0 && entry.displacement!=Vector2.zero)
        {
            var step=Vector2.ClampMagnitude(-entry.displacement,dt*1.15f);
            var target=shape;
            target.center+=step;
            if(!wall && !TouchesRider(target) && FreeStep(target.center,look)>1.32f &&
                PushPerson(id,entry,step))
            {
                if(entry.displacement==Vector2.zero) entry.passSide=0;
            }
            else entry.detour=.55f;
        }
        return false;
    }

    bool PushPerson(int id,PooledEntry entry,Vector2 delta)
    {
        float length=FreeStep(entry.shape.center,delta);
        var shape=entry.shape;
        var slot=allSlots[id];
        var origin=new Vector2(slot.x,slot.z);
        float travelled=0;
        while(length>0)
        {
            float step=Mathf.Min(.15f,length);
            shape.center+=delta.normalized*step;
            if((shape.center-origin).sqrMagnitude>16 || !Clear(id,shape) || !Fits(shape.center)) break;
            entry.shape=shape;
            travelled+=step;
            length-=step;
        }
        entry.displacement=entry.shape.center-origin;
        if(entry.displacement.sqrMagnitude<1e-8f) entry.displacement=Vector2.zero;
        return travelled>0;
    }

    // CharacterController.Move keeps the recoil constrained by real buildings.
    // Impacts are independent of the penalty timer, including glancing blows.
    public bool ResolveRider(CharacterController rider,bool scooter,float speed,ref Vector3 recoil)
    {
        bool hit=false;
        var t=rider.transform;
        var half=scooter ? ScooterHalf : Vector2.one*rider.radius;
        foreach(int id in moving)
        {
            var entry=activeObstacles[id];
            bool car=allSlots[id].type=="car";
            if(rider.bounds.min.y>cachedSurfaceY[id]+(car ? 1.55f : 1.78f) ||
               rider.bounds.max.y<cachedSurfaceY[id]) continue;
            var body=new Body(new Vector2(t.position.x,t.position.z),t.eulerAngles.y,half);
            if(!ScooterContact(body,entry.shape,out float depth,out var normal)) continue;
            var outward=new Vector3(normal.x,0,normal.y);
            if(car)
            {
                rider.Move(outward*(depth+.006f));
                if(entry.wait>0 && Mathf.Abs(speed)<3) continue;
                float closing=Vector2.Dot(entry.shape.forward,normal)*entry.speed
                    -Vector2.Dot(body.forward,normal)*speed;
                float power=Mathf.Clamp(7+Mathf.Max(closing,0)*.60f,7,17);
                recoil=outward*power;
                entry.wait=.34f;
                hit=true;
            }
            else
            {
                PushPerson(id,entry,-normal*(depth+.008f));
                if(ScooterContact(body,entry.shape,out var remaining,out var away))
                    rider.Move(new Vector3(away.x,0,away.y)*(remaining+.02f));
                if(entry.stagger<=0 && (entry.wait<=0 || Mathf.Abs(speed)>3))
                {
                    float power=Mathf.Clamp(6.5f+Mathf.Abs(speed)*.72f,6.5f,16);
                    var side=Vector2.Dot(entry.shape.center-body.center,body.right)>=0 ? 1f : -1f;
                    // A frontal strike throws the pedestrian clear of the
                    // path instead of trapping them against the front wheel.
                    entry.impulse=(-normal+body.right*(side*.85f*Mathf.Abs(Vector2.Dot(normal,body.forward)))).normalized*power;
                    entry.stagger=.52f;
                    entry.detour=1.5f;
                    entry.wait=.68f;
                    hit=true;
                }
                ApplySlotTransform(id,allSlots[id],entry);
            }
        }
        return hit;
    }
}
