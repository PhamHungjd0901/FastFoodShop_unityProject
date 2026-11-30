"""Generate the fitted one-piece shirt (requires NumPy and SciPy)."""
import runpy
from pathlib import Path
runpy.run_path(str(Path(__file__).with_name("generate_fitted_shirt.py")),run_name="__main__")
