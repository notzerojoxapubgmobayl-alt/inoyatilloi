using UnityEngine;

public partial class Game : MonoBehaviour {
  Rigidbody rb; WheelCollider[] wc = new WheelCollider[4]; Transform[] wv = new Transform[4];
  Transform cam, marker; Material baseMat;
  bool analog, useGyro, hand, reverse, carrying, settings, inCar;
  float steer, gas, brake, sens = 5, zero, fare; int money, trips, camMode, wheelId = -1;

  [RuntimeInitializeOnLoadMethod]
  static void Boot() { new GameObject("Game").AddComponent<Game>(); }

  GameObject Box(PrimitiveType t, Vector3 p, Vector3 s, Color c, Transform parent = null) {
    var g = GameObject.CreatePrimitive(t);
    g.transform.SetParent(parent, false);
    g.transform.localPosition = p; g.transform.localScale = s;
    var m = new Material(baseMat); m.color = c;
    g.GetComponent<Renderer>().sharedMaterial = m;
    return g;
  }

  void Start() {
    Application.targetFrameRate = 60;
    Screen.orientation = ScreenOrientation.LandscapeLeft;
    Screen.sleepTimeout = SleepTimeout.NeverSleep;
    baseMat = Resources.Load<Material>("M");
    money = PlayerPrefs.GetInt("money", 0); trips = PlayerPrefs.GetInt("trips", 0);
    useGyro = PlayerPrefs.GetInt("gyro", 0) == 1; analog = PlayerPrefs.GetInt("analog", 0) == 1;
    sens = PlayerPrefs.GetFloat("sens", 5); zero = PlayerPrefs.GetFloat("zero", 0);
    var sun = new GameObject("Sun").AddComponent<Light>();
    sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
    sun.transform.rotation = Quaternion.Euler(50, -30, 0);
    City(); Car(); NewOrder(); ExtraStart();
    cam = Camera.main ? Camera.main.transform : new GameObject("Cam").AddComponent<Camera>().transform;
  }

  void City() {
    Box(PrimitiveType.Cube, new Vector3(0, -.5f, 0), new Vector3(500, 1, 500), new Color(.2f, .2f, .22f));
    Random.InitState(7);
    for (int x = -4; x < 4; x++) for (int z = -4; z < 4; z++) {
      var c = new Vector3(x * 60 + 30, 0, z * 60 + 30);
      Box(PrimitiveType.Cube, c + Vector3.up * .05f, new Vector3(44, .1f, 44), new Color(.45f, .55f, .35f));
      for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2) {
        float h = Random.Range(6, 28);
        Box(PrimitiveType.Cube, c + new Vector3(i * 11, h / 2, j * 11), new Vector3(16, h, 16),
          Color.HSVToRGB(Random.Range(.05f, .6f), .25f, .85f));
      }
    }
    // Teleminora
    Box(PrimitiveType.Cylinder, new Vector3(235, 45, 235), new Vector3(5, 45, 5), Color.white);
    Box(PrimitiveType.Sphere, new Vector3(235, 70, 235), new Vector3(14, 7, 14), Color.gray);
    marker = Box(PrimitiveType.Cylinder, Vector3.zero, new Vector3(5, 8, 5), Color.yellow).transform;
    Destroy(marker.GetComponent<Collider>());
    // chegaralar
    for (int s = -1; s <= 1; s += 2) {
      Box(PrimitiveType.Cube, new Vector3(s * 250, 2, 0), new Vector3(2, 4, 500), Color.gray);
      Box(PrimitiveType.Cube, new Vector3(0, 2, s * 250), new Vector3(500, 4, 2), Color.gray);
    }
  }

  void Car() {
    var car = new GameObject("Cobalt"); car.transform.position = new Vector3(0, 1, 0);
    var col = car.AddComponent<BoxCollider>(); col.center = new Vector3(0, .5f, 0); col.size = new Vector3(1.8f, .8f, 4.2f);
    rb = car.AddComponent<Rigidbody>(); rb.mass = 1200; rb.centerOfMass = new Vector3(0, 0, 0);
    rb.interpolation = RigidbodyInterpolation.Interpolate;
    foreach (var p in new[] { new Vector4(.5f, 0, 1.8f, 4.2f), new Vector4(1.05f, -.3f, 1.6f, 2f) }) {
      var b = Box(PrimitiveType.Cube, new Vector3(0, p.x, p.y), new Vector3(p.z, .6f, p.w), Color.white, car.transform);
      DestroyImmediate(b.GetComponent<Collider>());
    }
    Box(PrimitiveType.Cube, new Vector3(0, 1.45f, -.3f), new Vector3(.6f, .2f, .3f), Color.yellow, car.transform)
      .GetComponent<Collider>().enabled = false;
    for (int i = 0; i < 4; i++) {
      var w = new GameObject("W").transform; w.SetParent(car.transform, false);
      w.localPosition = new Vector3(i % 2 == 0 ? -.9f : .9f, .25f, i < 2 ? 1.4f : -1.4f);
      var c = wc[i] = w.gameObject.AddComponent<WheelCollider>();
      c.radius = .35f; c.suspensionDistance = .2f;
      var sp = c.suspensionSpring; sp.spring = 30000; sp.damper = 4000; c.suspensionSpring = sp;
      wv[i] = new GameObject("V").transform;
      var v = Box(PrimitiveType.Cylinder, Vector3.zero, new Vector3(.7f, .15f, .7f), Color.black, wv[i]);
      v.transform.localRotation = Quaternion.Euler(0, 0, 90);
      DestroyImmediate(v.GetComponent<Collider>());
    }
  }

  Vector3 RoadPoint() { return new Vector3(Random.Range(-3, 4) * 60, 0, Random.Range(-200, 200)); }
  void NewOrder() { carrying = false; marker.position = RoadPoint(); }

  // Ekran 1280x720 virtual o'lchamda
  Rect RWheel = new Rect(40, 420, 270, 270), RGas = new Rect(1110, 440, 130, 250), RBrake = new Rect(950, 520, 130, 170),
       RHand = new Rect(810, 590, 110, 100), RRev = new Rect(810, 470, 110, 100);
  float K { get { return Mathf.Min(Screen.width / 1280f, Screen.height / 720f); } }
  Vector2 V(Vector2 p) { return new Vector2(p.x, Screen.height - p.y) / K; }
  // o'ng va pastki tugmalar ekran chetiga yopishadi
  Rect Place(Rect r) { if (r.x > 640) r.x += Screen.width / K - 1280; r.y += Screen.height / K - 720; return r; }

  float Pedal(Rect r, Vector2 p) { return analog ? Mathf.Clamp01((r.yMax - p.y) / (r.height * .85f)) : 1; }

  void Update() {
    gas = brake = 0; hand = false; float target = 0; bool held = false;
    foreach (var t in Input.touches) {
      if (settings || garage) break;
      var p = V(t.position); bool down = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
      if (!useGyro && t.phase == TouchPhase.Began && Place(RWheel).Contains(p)) wheelId = t.fingerId;
      if (t.fingerId == wheelId) {
        if (!down) { wheelId = -1; continue; }
        held = true; target = Mathf.Clamp((p.x - Place(RWheel).center.x) / 120 * sens / 5, -1, 1);
        continue;
      }
      if (!down) continue;
      if (Place(RGas).Contains(p)) gas = Pedal(Place(RGas), p);
      if (Place(RBrake).Contains(p)) brake = Pedal(Place(RBrake), p);
      if (Place(RHand).Contains(p)) hand = true;
      if (t.phase == TouchPhase.Began && Place(RRev).Contains(p) && rb.GetPointVelocity(rb.position).magnitude < 1) reverse = !reverse;
    }
    if (!held) wheelId = -1;
    if (useGyro) {
      float a = Input.acceleration.x - zero;
      target = Mathf.Abs(a) < .04f ? 0 : Mathf.Clamp(a * sens / 2.5f, -1, 1);
    }
    ExtraUpdate();
    steer = Mathf.MoveTowards(steer, target, Time.deltaTime * 4);

    float d = Vector3.Distance(Flat(rb.position), marker.position);
    if (d < 6 && rb.GetPointVelocity(rb.position).magnitude < 2) {
      if (!carrying) {
        carrying = true; var from = marker.position;
        do marker.position = RoadPoint(); while (Vector3.Distance(from, marker.position) < 100);
        fare = 5000 + Mathf.Round(Vector3.Distance(from, marker.position)) * 20;
      } else {
        money += (int)fare; trips++;
        PlayerPrefs.SetInt("money", money); PlayerPrefs.SetInt("trips", trips); PlayerPrefs.Save();
        NewOrder();
      }
    }
  }
  static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

  void LateUpdate() {
    for (int i = 0; i < 4; i++) { Vector3 p; Quaternion q; wc[i].GetWorldPose(out p, out q); wv[i].SetPositionAndRotation(p, q); }
    var car = rb.transform;
    var off = camMode == 0 ? new Vector3(0, 3.5f, -8) : new Vector3(-.3f, 1.7f, .3f);
    cam.position = car.TransformPoint(off);
    cam.rotation = car.rotation * Quaternion.Euler(camMode == 0 ? 12 : 3, 0, 0);
  }

  void OnGUI() {
    GUI.matrix = Matrix4x4.Scale(new Vector3(K, K, 1));
    GUI.skin.label.fontSize = GUI.skin.button.fontSize = GUI.skin.box.fontSize = 24;
    var to = marker.position - Flat(rb.position);
    float ang = Vector3.SignedAngle(Flat(rb.transform.forward), to, Vector3.up);
    string dir = Mathf.Abs(ang) < 30 ? "oldinda" : Mathf.Abs(ang) > 150 ? "orqada" : ang > 0 ? "o‘ngda" : "chapda";
    GUI.Box(new Rect(20, 20, 640, 110), (carrying ? "Manzilga olib boring (" + fare + " so‘m)" : "Mijozni oling")
      + "\n" + (int)to.magnitude + " m, " + dir + "\nPul: " + money + " so‘m | Safarlar: " + trips);
    GUI.Box(new Rect(670, 20, 180, 60), (int)(rb.GetPointVelocity(rb.position).magnitude * 3.6f) + " km/soat");
    float right = Screen.width / K;
    if (GUI.Button(new Rect(right - 200, 20, 180, 60), "Sozlamalar")) settings = !settings;
    if (GUI.Button(new Rect(right - 390, 20, 180, 60), "Kamera")) camMode = 1 - camMode;
    ExtraGUI();
    if (settings) {
      GUI.Box(new Rect(340, 160, 600, 380), "Sozlamalar");
      if (GUI.Button(new Rect(370, 210, 540, 60), useGyro ? "Rul: giroskop" : "Rul: ekranda")) useGyro = !useGyro;
      if (GUI.Button(new Rect(370, 280, 540, 60), analog ? "Pedal: analog" : "Pedal: oddiy")) analog = !analog;
      GUI.Label(new Rect(370, 355, 250, 40), "Sezgirlik: " + (int)sens);
      sens = Mathf.Round(GUI.HorizontalSlider(new Rect(620, 370, 290, 40), sens, 1, 10));
      if (GUI.Button(new Rect(370, 410, 540, 60), "Kalibrlash (telefonni tekis tuting)")) zero = Input.acceleration.x;
      if (GUI.Button(new Rect(370, 475, 540, 55), "Saqlash")) {
        PlayerPrefs.SetInt("gyro", useGyro ? 1 : 0); PlayerPrefs.SetInt("analog", analog ? 1 : 0);
        PlayerPrefs.SetFloat("sens", sens); PlayerPrefs.SetFloat("zero", zero); PlayerPrefs.Save(); settings = false;
      }
      return;
    }
    if (!useGyro) {
      var r = Place(RWheel); var m = GUI.matrix;
      GUIUtility.RotateAroundPivot(steer * 120, r.center * K);
      GUI.Box(r, "|\n\n— RUL —"); GUI.matrix = m;
    }
    GUI.Box(Place(RGas), "GAZ\n" + (int)(gas * 100) + "%");
    GUI.Box(Place(RBrake), "TORMOZ\n" + (int)(brake * 100) + "%");
    GUI.Box(Place(RHand), "QO‘L\nTORMOZI");
    GUI.Box(Place(RRev), reverse ? "R" : "D");
  }
}
