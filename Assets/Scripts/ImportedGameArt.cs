using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

// Runtime wrappers retain the publishers' meshes/materials and the game's collision layout.
public static class ImportedGameArt
{
    static GameObject Load(string name) => Resources.Load<GameObject>("DeathTrivial/Imported/" + name);
    public static Bounds BoundsOf(GameObject go)
    {
        Renderer[] renderers=go.GetComponentsInChildren<Renderer>();
        Bounds b=new Bounds(go.transform.position,Vector3.zero);
        bool first=true;
        foreach(Renderer r in renderers) {if(first){b=r.bounds;first=false;}else b.Encapsulate(r.bounds);}
        return b;
    }
    public static GameObject Model(string name, Transform parent, Vector3 position, Vector3 size, Quaternion rotation, bool uniform=false)
    {
        GameObject prefab=Load(name); if(prefab==null) return null;
        GameObject wrapper=new GameObject(name+" visual");
        GameObject model=Object.Instantiate(prefab,wrapper.transform);
        model.transform.localPosition=Vector3.zero; model.transform.localRotation=rotation;
        foreach(Collider c in model.GetComponentsInChildren<Collider>()) c.enabled=false;
        foreach(Rigidbody body in model.GetComponentsInChildren<Rigidbody>()) {body.isKinematic=true;body.detectCollisions=false;}
        Bounds b=BoundsOf(model);
        Vector3 scale=new Vector3(size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z));
        if(uniform) scale=Vector3.one*Mathf.Min(scale.x,scale.y,scale.z);
        wrapper.transform.localScale=scale;
        b=BoundsOf(model);
        model.transform.position-=b.center;
        wrapper.transform.position=position;
        wrapper.transform.SetParent(parent,true);
        return wrapper;
    }
    public static void Surface(GameObject block)
    {
        string n=block.name.ToLowerInvariant();
        bool wall=n.Contains("wall") || n.Contains("lintel");
        bool floor=n.Contains("floor");
        bool roof=n.Contains("roof") || n.Contains("ceiling");
        if(!wall&&!floor&&!roof) return;
        Renderer source=block.GetComponent<Renderer>(); if(source==null) return;
        Bounds b=source.bounds;
        if(roof && Vault(block,b)) { source.enabled=false; return; }
        string asset=wall?"Wall":"Tile";
        if(Load(asset)==null) return;
        // Renderers are replaced; the original box remains the reliable collision surface.
        int nx=wall&&b.size.x<b.size.z?1:Mathf.Max(1,Mathf.CeilToInt(b.size.x/2.5f));
        int nz=wall&&b.size.z<=b.size.x?1:Mathf.Max(1,Mathf.CeilToInt(b.size.z/2.5f));
        Vector3 cell=new Vector3(b.size.x/nx,b.size.y,b.size.z/nz);
        Quaternion rot=wall&&b.size.x<b.size.z?Quaternion.Euler(0,90,0):Quaternion.identity;
        for(int x=0;x<nx;x++) for(int z=0;z<nz;z++)
        {
            Vector3 p=b.min+new Vector3((x+.5f)*cell.x,cell.y/2,(z+.5f)*cell.z);
            Model(asset,block.transform,p,cell,rot);
        }
        source.enabled=false;
    }
    // Original barrel-vault mesh, sharing the imported dungeon stone material.
    static bool Vault(GameObject block, Bounds bounds)
    {
        if(Load("DungeonVault")==null) return false;
        Material stone=Resources.Load<Material>("DeathTrivial/Imported/VaultStone");
        if(stone==null) return false;
        float rise=bounds.size.x>5f?.45f:.28f;
        float top=bounds.min.y-.015f;
        int bays=Mathf.Max(1,Mathf.CeilToInt(bounds.size.z/2.5f));
        float length=bounds.size.z/bays;
        for(int bay=0;bay<bays;bay++)
        {
            Vector3 position=new Vector3(bounds.center.x,top-rise/2,bounds.min.z+(bay+.5f)*length);
            GameObject vault=Model("DungeonVault",block.transform,position,new Vector3(bounds.size.x,rise,length),Quaternion.identity);
            foreach(Renderer renderer in vault.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial=stone;
        }
        // Segmented ribs follow the vault and frame each bay without adding collision.
        for(int bay=0;bay<=bays;bay++)
        for(int segment=0;segment<12;segment++)
        {
            float u=-1f+segment/6f, v=-1f+(segment+1)/6f;
            float z=bounds.min.z+bay*length;
            Vector3 a=new Vector3(bounds.center.x+u*bounds.extents.x,top-rise*u*u-.06f,z);
            Vector3 b=new Vector3(bounds.center.x+v*bounds.extents.x,top-rise*v*v-.06f,z);
            GameObject rib=GameObject.CreatePrimitive(PrimitiveType.Cube);
            rib.name="Vault stone rib";
            rib.GetComponent<Collider>().enabled=false;
            rib.GetComponent<Renderer>().sharedMaterial=stone;
            rib.transform.position=(a+b)/2;
            rib.transform.rotation=Quaternion.FromToRotation(Vector3.right,b-a);
            rib.transform.localScale=new Vector3(Vector3.Distance(a,b)+.015f,.12f,.16f);
            rib.transform.SetParent(block.transform,true);
        }
        return true;
    }
    public static GameObject Monster(Transform root, Vector3 feet)
    {
        GameObject prefab=Load("Golem");
        if(prefab==null)return null;
        // Keep the moving root at floor level; the death sequence moves this root every frame.
        GameObject go=new GameObject("Golem - full size attacker");
        GameObject model=Object.Instantiate(prefab,go.transform);
        model.transform.localPosition=Vector3.zero;
        model.transform.localRotation=Quaternion.identity;
        foreach(Collider c in model.GetComponentsInChildren<Collider>()) c.enabled=false;
        foreach(Rigidbody body in model.GetComponentsInChildren<Rigidbody>())
        { body.isKinematic=true; body.detectCollisions=false; }
        // Scale by height instead of squeezing the broad shoulders into a small box.
        Bounds bounds=BoundsOf(model);
        model.transform.localScale*=2.6f/Mathf.Max(.001f,bounds.size.y);
        bounds=BoundsOf(model);
        model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        go.transform.position=feet;
        go.transform.SetParent(root,true);
        go.AddComponent<ImportedMonsterMotion>(); return go;
    }
}

public class ImportedMonsterMotion : MonoBehaviour
{
    PlayableGraph graph;
    AnimationClipPlayable walk,attack;
    AnimationMixerPlayable mixer;
    float age;
    void Start()
    {
        Animator animator=GetComponentInChildren<Animator>();
        AnimationClip w=Resources.Load<AnimationClip>("DeathTrivial/Imported/GolemWalk");
        AnimationClip a=Resources.Load<AnimationClip>("DeathTrivial/Imported/GolemAttack");
        if(animator==null||w==null||a==null)return;
        animator.runtimeAnimatorController=null; animator.applyRootMotion=false;
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        graph=PlayableGraph.Create("Golem approach and attack");
        var output=AnimationPlayableOutput.Create(graph,"Golem",animator);
        mixer=AnimationMixerPlayable.Create(graph,2);
        walk=AnimationClipPlayable.Create(graph,w); attack=AnimationClipPlayable.Create(graph,a);
        graph.Connect(walk,0,mixer,0);graph.Connect(attack,0,mixer,1);
        mixer.SetInputWeight(0,1); mixer.SetInputWeight(1,0);
        output.SetSourcePlayable(mixer);graph.Play();
    }
    void Update()
    {
        if(!graph.IsValid())return;
        age+=Time.deltaTime;
        float weight=Mathf.Clamp01((age-.8f)/.2f);
        attack.SetTime(Mathf.Max(0,age-.8f));
        mixer.SetInputWeight(0,1-weight);mixer.SetInputWeight(1,weight);
    }
    void OnDestroy(){if(graph.IsValid())graph.Destroy();}
}
