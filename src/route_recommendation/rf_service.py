"""Local-only RF inference service; a shared secret is required on every request.

Only load a model artifact you trust. The model is fixed at process startup.
"""
import argparse
import hmac
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
import sys

import joblib
import numpy as np
import pandas as pd
import sklearn

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root))
from src.route_recommendation.rf_features import MODEL_FEATURES, build_features

MAX_BODY = 1_000_000


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--model-dir", type=Path, required=True, help="Trusted model directory with route_rf.joblib and metadata.json")
    parser.add_argument("--port", type=int, default=8765)
    args = parser.parse_args()
    secret = os.environ.get("FLIGHTAI_ROUTE_MODEL_TOKEN", "")
    if len(secret) < 32:
        parser.error("Set FLIGHTAI_ROUTE_MODEL_TOKEN to a random secret of at least 32 characters.")
    metadata = json.loads((args.model_dir / "metadata.json").read_text(encoding="utf-8"))
    if (metadata.get("scikit_learn") != sklearn.__version__ or metadata.get("pandas") != pd.__version__
            or metadata.get("numpy") != np.__version__ or metadata.get("joblib") != joblib.__version__):
        parser.error("Python package versions differ from the model metadata; use the training environment.")
    model = joblib.load(args.model_dir / "route_rf.joblib")
    if metadata.get("features") != list(MODEL_FEATURES):
        parser.error("Model feature metadata differs from the service contract.")

    class Handler(BaseHTTPRequestHandler):
        def log_message(self, format, *args):
            # Never log request bodies, user history, or the authentication header.
            pass

        def respond(self, status, data):
            body = json.dumps(data, ensure_ascii=True, allow_nan=False).encode("utf-8")
            self.send_response(status)
            self.send_header("Content-Type", "application/json")
            self.send_header("Cache-Control", "no-store")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

        def do_POST(self):
            if self.path != "/predict":
                return self.respond(404, {"error": "Not found"})
            supplied = self.headers.get("X-Model-Token", "")
            if not hmac.compare_digest(supplied.encode("utf-8"), secret.encode("utf-8")):
                return self.respond(401, {"error": "Unauthorized"})
            try:
                size = int(self.headers.get("Content-Length", "0"))
                if size <= 0 or size > MAX_BODY:
                    return self.respond(413, {"error": "Invalid request size"})
                payload = json.loads(self.rfile.read(size))
                if not isinstance(payload, dict) or not isinstance(payload.get("history"), list):
                    raise ValueError("Invalid request")
                features = build_features(payload["history"], payload["snapshot_date"])
                if features is None:
                    return self.respond(400, {"error": "History is required"})
                probabilities = model.predict_proba(pd.DataFrame([features], columns=MODEL_FEATURES))[0]
                classes = model.named_steps["forest"].classes_
                indexes = np.argsort(-probabilities, kind="stable")[:3]
                routes = []
                for i in indexes:
                    parts = str(classes[i]).split(" → ")
                    if len(parts) != 2 or not all(parts):
                        raise ValueError("Invalid model route")
                    routes.append({"origin": parts[0], "destination": parts[1]})
                return self.respond(200, {"method": "random_forest", "recommendations": routes})
            except (ValueError, TypeError, KeyError, json.JSONDecodeError):
                return self.respond(400, {"error": "Invalid history or snapshot date"})

    server = ThreadingHTTPServer(("127.0.0.1", args.port), Handler)
    print(f"RF service listening on 127.0.0.1:{server.server_port}", flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
