# Galea Introduction Demo

## Version Information
**Unity:** 2021.3.9f1

**Render Pipeline:** URP 12.1.7

**Varjo XR Plugin:** 3.2.0 

**OpenBCI SDK:** 0.1.1

## Closed Source Libraries and Assets
Shapes v4.2.1  ( https://acegikmo.com/shapes/ ) 

## Usage
### Command line arguments 
| Flag                     | Description                                                                                                     |
|--------------------------|-----------------------------------------------------------------------------------------------------------------|
| `--ip 000.000.000.000`   | Specify the IP address of the HMD.                                                                              |
| `--noeegsound`           | Turns off the EEG sounds                                                                                        |
| `--emgcubehardmode`      | by default the EMG cube locks rotation when it is aligned correctly, this flag will turn **off** that behavior. |
| `--backgroundVolume 0.5` | Specify the volume of the background audio (0-1 range)                                                          |

### Hotkeys

|          key | Description                          | 
|-------------:|:-------------------------------------|
|          `d` | Turn on/off the data view            |
|          `c` | Show/Hide the credits screen         | 
|          `r` | Restart the demo                     |
| `right arrow`| skip to the next section of the demo |
|        `esc` | Exit the demo / Cancel               |
|      `enter` | Confirm                              |
|   `numpad 9` | Rotate EMG Cube Up                   |
|   `numpad 3` | Rotate EMG Cube Down                 |
|   `numpad 4` | Rotate EMG Cube Left                 |
|   `numpad 6` | Rotate EMG Cube Right                |