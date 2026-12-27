using UnityEngine;

public partial class Game {
  string[] names = { "Matiz", "Nexia 3", "Cobalt", "Malibu" };
  int[] price = { 0, 60000, 150000, 400000 };
  float[] mass = { 850, 1100, 1200, 1500 }, power = { 550, 800, 950, 1500 }, top = { 130, 165, 175, 220 };
  Color[] paint = { Color.red, Color.gray, Color.white, new Color(.1f, .15f, .3f) };
  int car, own = 1; float fuel = 100, health = 100; bool garage;
  Transform station, sunT; Rigidbody[] traffic = new Rigidbody[12];

  void ExtraStart() {
    car = PlayerPrefs.GetInt("car", 0); own = PlayerPrefs.GetInt("own", 1);
    fuel = PlayerPrefs.GetFloat("fuel", 100); health = PlayerPrefs.GetFloat("health", 100);
    Apply();
    gfx = PlayerPrefs.GetInt("gfx", 1); fps = PlayerPrefs.GetInt("fps", 60); Graphics();
    rb.gameObject.AddComponent<Hit>().game = this;
    wc[0].ConfigureVehicleSubsteps(5, 12, 15);
    foreach (var w in wc) {
      var f = w.forwardFriction; f.stiffness = 1.6f; w.forwardFriction = f;
    }
    sunT = GameObject.Find("Sun").transform;
    station = Box(PrimitiveType.Cube, new Vector3(0, .1f, 60), new Vector3(10, .1f, 10), Color.green).transform;
    Destroy(station.GetComponent<Collider>());
    for (int i = 0; i < traffic.Length; i++) {
      var p = new Vector3((i % 6 - 3) * 60 + 4, .9f, Random.Range(-220, 220));
      if (Mathf.Abs(p.x) < 10) p.z = -100 - i * 5;
      var g = Box(PrimitiveType.Cube, p, new Vector3(1.8f, 1.3f, 4), Color.HSVToRGB(i / 12f, .7f, .8f));
      traffic[i] = g.AddComponent<Rigidbody>(); traffic[i].isKinematic = true;
    }
  }

  int gfx = 1, fps = 60;
  string[] Levels = { "Past", "O‘rta", "Yuqori", "Ultra" };
  void Graphics() {
    Application.targetFrameRate = fps; QualitySettings.vSyncCount = 0;
    QualitySettings.shadows = gfx == 0 ? ShadowQuality.Disable : ShadowQuality.All;
    QualitySettings.shadowDistance = gfx * 50;
    QualitySettings.antiAliasing = gfx == 3 ? 4 : gfx == 2 ? 2 : 0;
    PlayerPrefs.SetInt("gfx", gfx); PlayerPrefs.SetInt("fps", fps); PlayerPrefs.Save();
  }

  void Apply() {
    rb.mass = mass[car];
    for (int i = 0; i < 2; i++) rb.transform.GetChild(i).GetComponent<Renderer>().material.color = paint[car];
    foreach (var w in wc) {
      var s = w.suspensionSpring; s.spring = mass[car] * 28; s.damper = mass[car] * 3.5f; s.targetPosition = .5f;
      w.suspensionSpring = s;
    }
  }

  void Save() {
    PlayerPrefs.SetInt("money", money); PlayerPrefs.SetInt("car", car); PlayerPrefs.SetInt("own", own);
    PlayerPrefs.SetFloat("fuel", fuel); PlayerPrefs.SetFloat("health", health); PlayerPrefs.Save();
  }
  void OnApplicationPause(bool p) { if (p && rb) Save(); }

  public void Damage(float v) { if (v > 4) health = Mathf.Max(10, health - (v - 4) * 2); }

  void FixedUpdate() {
    float ms = rb.GetPointVelocity(rb.worldCenterOfMass).magnitude, speed = ms * 3.6f;
    float torque = 0;
    if (fuel > 0 && speed < (reverse ? 30 : top[car]))
      torque = gas * (1 - brake) * power[car] * (health / 200 + .5f) * (reverse ? -.7f : 1);
    fuel = Mathf.Max(0, fuel - gas * Time.fixedDeltaTime * .25f);
    for (int i = 0; i < 4; i++) {
      WheelHit h; bool ground = wc[i].GetGroundHit(out h);
      float slip = ground ? Mathf.Abs(h.forwardSlip) : 0;
      wc[i].steerAngle = i < 2 ? steer * Mathf.Lerp(35, 10, speed / 120) : 0;
      wc[i].motorTorque = i < 2 ? torque * (slip > .5f ? .4f : 1) : 0;          // TCS
      float b = brake * (i < 2 ? 2800 : 1800) * (slip > .4f && speed > 8 ? .4f : 1); // ABS
      if (hand && i >= 2) b += 5000;
      if (gas == 0) b += 60;
      wc[i].brakeTorque = b;
      var side = wc[i].sidewaysFriction; side.stiffness = hand && i >= 2 ? .9f : 2; wc[i].sidewaysFriction = side;
    }
    for (int a = 0; a < 4; a += 2) { // stabilizator
      float l = Travel(wc[a]), r = Travel(wc[a + 1]), f = (l - r) * mass[car] * 5;
      if (l < 1) rb.AddForceAtPosition(wc[a].transform.up * -f, wc[a].transform.position);
      if (r < 1) rb.AddForceAtPosition(wc[a + 1].transform.up * f, wc[a + 1].transform.position);
    }
    rb.AddForce(-rb.transform.up * ms * 40);
    foreach (var t in traffic) {
      var ahead = rb.position - t.position;
      if (Mathf.Abs(ahead.x) < 3 && ahead.z > 0 && ahead.z < 12) continue;
      var p = t.position + Vector3.forward * 9 * Time.fixedDeltaTime;
      if (p.z > 230) { t.position = new Vector3(p.x, p.y, -230); continue; }
      t.MovePosition(p);
    }
  }

  float Travel(WheelCollider w) {
    WheelHit h;
    if (!w.GetGroundHit(out h)) return 1;
    return Mathf.Clamp01((-w.transform.InverseTransformPoint(h.point).y - w.radius) / w.suspensionDistance);
  }

  void ExtraUpdate() {
    sunT.Rotate(Vector3.right, Time.deltaTime * .8f, Space.World);
    RenderSettings.ambientIntensity = Mathf.Clamp(-sunT.forward.y * 2, .25f, 1);
    if (Vector3.Distance(Flat(rb.position), Flat(station.position)) < 7 && rb.GetPointVelocity(rb.position).magnitude < 1
        && (fuel < 95 || health < 100)) {
      int cost = (int)((100 - fuel) * 100 + (100 - health) * 200);
      money = Mathf.Max(0, money - cost); fuel = health = 100; Save();
    }
  }

  void ExtraGUI() {
    float right = Screen.width / K;
    GUI.Box(new Rect(20, 140, 640, 45), "Yoqilg‘i " + (int)fuel + "% | Holat " + (int)health + "% | Servis: yashil joy");
    if (GUI.Button(new Rect(right - 200, 90, 180, 60), "Garaj")) { garage = !garage; settings = false; }
    if (GUI.Button(new Rect(right - 390, 90, 180, 60), "Tiklash")) {
      rb.transform.SetPositionAndRotation(new Vector3(0, 1, 0), Quaternion.identity);
      rb.velocity = rb.angularVelocity = Vector3.zero;
    }
    if (settings) {
      if (GUI.Button(new Rect(340, 550, 295, 60), "Grafika: " + Levels[gfx])) { gfx = (gfx + 1) % 4; Graphics(); }
      if (GUI.Button(new Rect(645, 550, 295, 60), "FPS: " + fps)) { fps = 90 - fps; Graphics(); }
    }
    if (!garage) return;
    for (int i = 0; i < 4; i++) {
      bool has = (own & (1 << i)) != 0;
      string text = names[i] + (car == i ? " (tanlangan)" : has ? "" : " : " + price[i] + " so‘m");
      if (GUI.Button(new Rect(340, 200 + i * 75, 600, 65), text) && (has || money >= price[i])
          && rb.GetPointVelocity(rb.position).magnitude < 1) {
        if (!has) { money -= price[i]; own |= 1 << i; }
        car = i; Apply(); Save(); garage = false;
      }
    }
  }
}

public class Hit : MonoBehaviour {
  public Game game;
  void OnCollisionEnter(Collision c) { game.Damage(c.relativeVelocity.magnitude); }
}
