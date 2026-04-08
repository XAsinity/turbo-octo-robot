# Complete Setup Guide - HDRP Day/Night Cycle & Weather System

**Everything you need to set up the procedural day/night cycle and weather system from scratch.**

**Unity Version:** 2020.3+ with HDRP  
**Target:** .NET Standard 2.1

---

## 📋 Table of Contents

1. [Prerequisites](#prerequisites)
2. [Step-by-Step Setup](#step-by-step-setup)
3. [Verification & Testing](#verification-testing)
4. [Troubleshooting](#troubleshooting)
5. [API Reference](#api-reference)
6. [Customization](#customization)

---

<a name="prerequisites"></a>
## ✅ Prerequisites

Before starting, make sure you have:

- ✅ Unity 2020.3 or newer
- ✅ HDRP (High Definition Render Pipeline) installed and configured
- ✅ A scene with HDRP settings applied
- ✅ Basic understanding of Unity's Hierarchy and Inspector

**Important:** This system is designed for HDRP. It will NOT work with Built-in or URP.

---

<a name="step-by-step-setup"></a>
## 🚀 Step-by-Step Setup

### **Step 1: Verify Project Files**

Make sure these files exist in your project:

```
Assets/
├── Shaders/
│   └── ProceduralSkybox.shader
├── Scripts/
│   ├── DayNightCycleController.cs
│   ├── WeatherSystem.cs
│   └── Editor/
│       ├── DayNightCycleControllerEditor.cs
│       ├── WeatherSystemEditor.cs
│       └── VolumeProfileGenerator.cs
```

**If files are missing:** The system won't work. Re-download or regenerate the package.

---

### **Step 2: Create the Skybox Material**

1. **Project window** → Navigate to `Assets/Materials` (create this folder if it doesn't exist)
2. **Right-click** → **Create** → **Material**
3. **Name it:** `ProceduralSkyboxMaterial`
4. **Inspector** → **Shader** dropdown → Search for **"Custom/ProceduralSkybox"**
5. Select the shader

**Expected result:** The material preview should show a gradient (blue/purple). If it's **bright magenta**, the shader has compilation errors - check the Console.

---

### **Step 3: Create Day/Night Controller GameObject**

1. **Hierarchy** → Right-click → **Create Empty**
2. **Name it:** `DayNightController`
3. **Inspector** → **Add Component** → Search for **"DayNightCycleController"**
4. **Skybox Material** field → Drag `ProceduralSkyboxMaterial` from Project window

**Expected result:** The Inspector should show all the controller settings (Time Settings, Sun and Moon Settings, etc.)

---

### **Step 4: Configure Main Camera**

1. **Hierarchy** → Select **Main Camera**
2. **Inspector** → **Camera** component
3. **Clipping Planes** → **Far:** Change to **1000** or higher

**Why:** Skybox won't render if the far plane is too small.

---

### **Step 5: Remove HDRP Volume Conflicts (CRITICAL)**

HDRP's Volume system will override our custom skybox. You must disable it:

**Option A: If you have a Volume GameObject in your scene**

1. **Hierarchy** → Select the **Volume** GameObject (might be called "Sky and Fog Volume" or "Global Volume")
2. **Inspector** → **Volume** component
3. Find **Visual Environment** override
4. **Uncheck the checkbox** next to "Visual Environment" to disable it completely
5. **OR** expand Visual Environment → **Uncheck "Sky Type"**

**Option B: If you don't have a Volume**

Skip this step - you're good to go!

**Expected result:** No Volume will control the sky. Our custom skybox will have full control.

---

### **Step 6: First Test - Press Play!**

1. **Save your scene** (Ctrl+S / Cmd+S)
2. **Press Play** ▶️
3. **Select DayNightController** in Hierarchy
4. **Inspector** → Enable **"Enable Extended Debug"** checkbox

**What you should see:**

- ✅ Console logs: `[DayNightController] Skybox applied via RenderSettings.`
- ✅ Console logs: Material properties showing colors (Day Top Color, Sun Color, etc.)
- ✅ Sky appears (should be blue/gradient during day, dark at night)

**If sky is BLACK:**
- Check Console for `[DEBUG] RenderSettings.skybox was overridden!` 
- If you see this, a Volume is still overriding - go back to Step 5
- Make sure Extended Debug is enabled to see these messages

---

### **Step 7: Create Sun and Moon Lights (Optional but Recommended)**

These lights will illuminate your scene and rotate with the day/night cycle.

**Create Sun Light:**

1. **Hierarchy** → Right-click → **Light** → **Directional Light**
2. **Name it:** `Sun`
3. **Inspector** → **Light** component:
   - **Type:** Directional
   - **Color:** `(255, 244, 214)` - warm white
   - **Intensity:** `1.5` (for HDRP)
   - **Mode:** Realtime
   - **Shadows:** Soft Shadows
4. **Transform:**
   - **Position:** `(0, 10, 0)`
   - **Rotation:** `(50, 0, 0)`

5. **Assign to controller:**
   - Select `DayNightController`
   - **Inspector** → **Sun Light** field → Drag the `Sun` GameObject here

**Create Moon Light:**

1. **Hierarchy** → Right-click → **Light** → **Directional Light**
2. **Name it:** `Moon`
3. **Inspector** → **Light** component:
   - **Type:** Directional
   - **Color:** `(153, 178, 255)` - cool blue
   - **Intensity:** `0.3` (for HDRP)
   - **Mode:** Realtime
   - **Shadows:** Soft Shadows
4. **Transform:**
   - **Position:** `(0, 10, 0)`
   - **Rotation:** `(230, 0, 0)`

5. **Assign to controller:**
   - Select `DayNightController`
   - **Inspector** → **Moon Light** field → Drag the `Moon` GameObject here

**Expected result:** Lights will automatically rotate and change intensity based on time of day.

---

### **Step 8: Test Day/Night Transitions**

1. **Press Play** ▶️
2. **Select DayNightController** in Hierarchy
3. **Inspector** → **Time Settings** → Adjust **Current Time** slider (0-24)

**Expected behavior:**

| Time | What You Should See |
|------|---------------------|
| **0:00 (Midnight)** | Dark sky, stars visible, moon overhead, cool blue lighting |
| **6:00 (Sunrise)** | Orange/red horizon glow, sky brightening, sun rising |
| **12:00 (Noon)** | Bright blue sky, sun overhead, warm lighting |
| **18:00 (Sunset)** | Orange/red horizon glow, sky darkening, sun setting |
| **24:00 (Midnight)** | Back to dark sky with stars |

**If nothing changes:**
- Enable **"Enable Extended Debug"** and check Console
- Look for `[DEBUG] Sun Height (Y): X.XX` - should change from positive (day) to negative (night)
- If Sun Height changes but sky doesn't, the shader might not be compiling correctly

---

### **Step 9: Weather System Setup (Optional)**

If you want dynamic weather (rain, snow, fog, etc.):

**Add Weather System Component:**

1. **Select DayNightController** in Hierarchy
2. **Inspector** → **Add Component** → Search for **"WeatherSystem"**

**Generate Weather Volume Profiles:**

1. **Unity menu** → **Tools** → **Weather System** → **Generate Volume Profiles**
2. Click **"Generate All Weather Volume Profiles"**
3. **Wait** for generation to complete
4. Profiles are created in `Assets/VolumeProfiles/Weather/`

**Create Weather Volume GameObject:**

1. **Hierarchy** → Right-click → **Volume** → **Box Volume**
2. **Name it:** `Weather Volume`
3. **Inspector** → **Volume** component:
   - **Mode:** Global
   - **Priority:** 1 (higher than any sky volumes)
4. Make it a **child** of `DayNightController` (drag it onto DayNightController in Hierarchy)

**Assign Volume Profiles:**

1. **Select DayNightController**
2. **Inspector** → **Weather System** component
3. **Weather Presets** section → For each weather type:
   - Clear → Assign `Weather_Clear.asset`
   - Rain → Assign `Weather_Rain.asset`
   - Snow → Assign `Weather_Snow.asset`
   - (etc. for all weather types)
4. **HDRP Volume** field → Drag the `Weather Volume` GameObject here

**Test Weather:**

1. **Press Play** ▶️
2. **Select DayNightController**
3. **Inspector** → **Weather System** → **Current Weather** dropdown
4. Change to **Rain**, **Snow**, **Fog**, etc.
5. Watch the smooth transitions

---

<a name="verification-testing"></a>
## ✅ Verification & Testing

### **Final Checklist**

Run through this checklist to verify everything works:

- [ ] **Sky appears** (not black, not magenta error shader)
- [ ] **Sky changes color** when adjusting Current Time slider
- [ ] **Sun appears** during day (time 6-18)
- [ ] **Stars appear** at night (time 18-6)
- [ ] **Moon appears** at night
- [ ] **Sun/Moon lights** rotate with time (if assigned)
- [ ] **Scene lighting** changes from warm (day) to cool (night)
- [ ] **Weather transitions** work smoothly (if Weather System added)
- [ ] **No console errors** (SerializedObject warnings from HDRP are harmless)

### **Performance Check**

1. **Press Play**
2. **Window** → **Analysis** → **Profiler**
3. Check **GPU** and **CPU** time
4. **Expected performance:**
   - Skybox rendering: ~0.5-1ms GPU
   - Weather system: ~0.3-0.5ms CPU
   - Particle effects: ~0.5-1ms GPU (if weather active)
   - **Total:** Should easily run at 60 FPS on modern hardware

---

<a name="troubleshooting"></a>
## 🔧 Troubleshooting

### **Problem: Sky is completely black**

**Solution 1:** Check Volume override
- Select any Volume in Hierarchy
- Inspector → Disable "Visual Environment" override
- Press Play again

**Solution 2:** Check RenderSettings override
- Enable "Extended Debug" on DayNightController
- Press Play
- Check Console for `[DEBUG] RenderSettings.skybox was overridden!`
- If you see this repeatedly, something is fighting for control
- Try deleting all Volume GameObjects temporarily

**Solution 3:** Check camera far plane
- Select Main Camera
- Inspector → Clipping Planes → Far → Set to 1000+

**Solution 4:** Check shader compilation
- Project → Assets/Shaders/ProceduralSkybox.shader
- Open it (double-click)
- Check Console for any shader errors
- If errors exist, re-import the shader file

---

### **Problem: Sky doesn't change with time**

**Solution 1:** Enable debug info
- Select DayNightController
- Enable "Enable Extended Debug"
- Press Play
- Check Console - look for `[DEBUG] Sun Height (Y): X.XX`
- If this value changes but sky doesn't, the material isn't receiving updates

**Solution 2:** Check material assignment
- Select DayNightController
- Inspector → Skybox Material field
- Make sure ProceduralSkyboxMaterial is assigned
- Try removing and re-assigning it

**Solution 3:** Force material refresh
- Stop Play mode
- Select ProceduralSkyboxMaterial in Project window
- Inspector → Right-click on shader name → Reimport

---

### **Problem: Bright magenta/pink material**

**Cause:** Shader compilation error

**Solution:**
1. Open Console (Ctrl+Shift+C / Cmd+Shift+C)
2. Look for shader errors (usually red text mentioning ProceduralSkybox.shader)
3. Common issues:
   - **Extra closing brace `}`** - check shader for syntax errors
   - **Missing texture declarations** - ensure `_SunTexture_TexelSize` and `_MoonTexture_TexelSize` are declared
4. Fix the error or re-import the shader file

---

### **Problem: Moon/Sun texture not showing**

**Cause:** Textures must be assigned AND have proper format

**Solution:**
1. Select ProceduralSkyboxMaterial
2. Inspector → Assign texture to Sun Texture or Moon Texture
3. Select the texture in Project window
4. Inspector → Texture Import Settings:
   - **Texture Type:** Default
   - **Alpha Source:** From Gray Scale or Input Texture Alpha
   - **sRGB:** Enabled (for color textures)
5. Click Apply
6. Test again

---

### **Problem: "SerializedObjectNotCreatableException" spam in Console**

**Cause:** HDRP's internal editor trying to create UI for null sky settings

**Solution:** These are **harmless warnings** from HDRP's package code, not our code. You can:
- **Ignore them** - they don't affect runtime
- **Filter Console** - Click the Console dropdown → Uncheck "Warning"
- **Fix them properly** - Delete all HDRP Volume GameObjects that reference sky settings you're not using

---

<a name="api-reference"></a>
## 💻 API Reference

### **Basic Time Control**

```csharp
using UnityEngine;

public class TimeController : MonoBehaviour
{
    private DayNightCycleController dayNight;
    
    void Start()
    {
        dayNight = FindObjectOfType<DayNightCycleController>();
    }
    
    // Set specific time
    public void SetToNoon()
    {
        dayNight.SetTime(12f); // 12:00 PM
    }
    
    // Change time speed
    public void FastForward()
    {
        dayNight.SetTimeSpeed(100f); // 100x speed
    }
    
    // Pause time
    public void FreezeTime()
    {
        dayNight.PauseTime();
    }
    
    // Resume time
    public void UnfreezeTime()
    {
        dayNight.ResumeTime();
    }
    
    // Check current time
    public void CheckTime()
    {
        float time = dayNight.GetCurrentTime(); // Returns 0-24
        Debug.Log($"Current time: {time}");
    }
    
    // Check if day or night
    public void CheckDayNight()
    {
        if (dayNight.IsDaytime())
        {
            Debug.Log("It's daytime!");
        }
        else
        {
            Debug.Log("It's nighttime!");
        }
    }
}
```

---

### **Weather Control**

```csharp
using UnityEngine;

public class WeatherController : MonoBehaviour
{
    private WeatherSystem weather;
    
    void Start()
    {
        weather = FindObjectOfType<WeatherSystem>();
    }
    
    // Change weather (smooth transition)
    public void MakeItRain()
    {
        weather.SetWeather(WeatherSystem.WeatherType.Rain);
    }
    
    // Change weather instantly (no transition)
    public void InstantSnow()
    {
        weather.SetWeatherImmediate(WeatherSystem.WeatherType.Snow);
    }
    
    // Get current weather
    public void CheckWeather()
    {
        WeatherSystem.WeatherType current = weather.GetCurrentWeather();
        Debug.Log($"Current weather: {current}");
    }
    
    // Enable auto weather changes
    public void EnableRandomWeather()
    {
        weather.EnableAutoWeather(true);
    }
}
```

---

### **Combined Example: Day/Night Event System**

```csharp
using UnityEngine;

public class DayNightEvents : MonoBehaviour
{
    private DayNightCycleController dayNight;
    private bool wasDay = true;
    
    void Start()
    {
        dayNight = FindObjectOfType<DayNightCycleController>();
    }
    
    void Update()
    {
        bool isDay = dayNight.IsDaytime();
        
        // Detect transition from night to day
        if (isDay && !wasDay)
        {
            OnSunrise();
        }
        
        // Detect transition from day to night
        if (!isDay && wasDay)
        {
            OnSunset();
        }
        
        wasDay = isDay;
    }
    
    void OnSunrise()
    {
        Debug.Log("🌅 Sunrise! Day is beginning.");
        // Your code here - e.g., spawn enemies, open shops, etc.
    }
    
    void OnSunset()
    {
        Debug.Log("🌇 Sunset! Night is falling.");
        // Your code here - e.g., spawn night creatures, close shops, etc.
    }
}
```

---

<a name="customization"></a>
## 🎨 Customization

### **Changing Sky Colors**

1. **Select ProceduralSkyboxMaterial** in Project window
2. **Inspector** → Adjust these colors:

**Realistic Earth Atmosphere:**
```
Day Sky Top: RGB(65, 130, 210) - True sky blue
Day Sky Bottom: RGB(140, 190, 230) - Horizon blue
Night Sky Top: RGB(5, 5, 13) - Very dark blue-black
Night Sky Bottom: RGB(13, 13, 26) - Slightly lighter
Horizon Color: RGB(255, 153, 102) - Warm orange for sunset
```

**Fantasy/Stylized:**
```
Day Sky Top: RGB(100, 150, 255) - Vibrant blue
Day Sky Bottom: RGB(200, 220, 255) - Bright cyan
Night Sky Top: RGB(20, 10, 40) - Deep purple
Night Sky Bottom: RGB(40, 20, 60) - Lighter purple
```

**Alien World:**
```
Day Sky Top: RGB(180, 100, 200) - Purple
Day Sky Bottom: RGB(255, 150, 180) - Pink
Sun Color: RGB(255, 200, 150) - Orange star
```

---

### **Adjusting Stars**

**Select ProceduralSkyboxMaterial** → Inspector:

**Subtle Stars (realistic):**
- Star Density: `800-1200`
- Star Brightness: `1.5-2.0`
- Star Size: `0.002-0.003`
- Star Twinkle Speed: `0.5-1.0`

**Prominent Stars (fantasy):**
- Star Density: `1500-2000`
- Star Brightness: `3.0-5.0`
- Star Size: `0.004-0.006`
- Star Color Variation: `1.0` (rainbow colors)

---

### **Sun & Moon Sizes**

**Select ProceduralSkyboxMaterial** → Inspector:

**Larger celestial bodies:**
- Sun Size: `0.06-0.1`
- Moon Size: `0.05-0.08`
- Sun Glow Size: `0.7-1.0`

**Realistic sizes:**
- Sun Size: `0.04`
- Moon Size: `0.03`
- Sun Glow Size: `0.5`

---

### **Using Custom Sun/Moon Textures**

1. **Import your texture** (1024x1024 PNG recommended)
2. **Select texture** in Project window
3. **Inspector** → Texture Import Settings:
   - **Texture Type:** Default
   - **Alpha Is Transparency:** ✅ Enabled
   - **Generate Mip Maps:** ✅ Enabled
4. Click **Apply**
5. **Select ProceduralSkyboxMaterial**
6. **Inspector** → Drag texture to **Sun Texture** or **Moon Texture** field
7. **Test in Play mode** - texture should appear on sun/moon

**Texture tips:**
- Use **alpha channel** for soft edges
- **White/grayscale** textures work best (they get tinted by Sun/Moon Color)
- **2048x2048** for high quality, **512x512** for performance

---

## 🎉 You're Done!

Your day/night cycle and weather system is now fully set up!

**What you have:**
- ✅ Beautiful procedural sky with sun, moon, stars, and Milky Way
- ✅ Dynamic day/night transitions
- ✅ Sun and moon lights that follow the cycle
- ✅ Optional weather system with 13 weather types
- ✅ Full scripting API for gameplay integration
- ✅ Optimized performance for 60+ FPS

**Next steps:**
- Customize sky colors to match your game's art style
- Add gameplay events triggered by day/night transitions
- Integrate weather effects into your game mechanics
- Adjust time speed for your desired day length

**Need help?** Re-read the Troubleshooting section or check the debug logs with "Enable Extended Debug" enabled.

Enjoy your dynamic sky! 🌅🌙⭐🌦️
