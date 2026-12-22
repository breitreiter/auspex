# A written exam's configurations as auspex resolves them: `from` followed, who does the work field by field, `set`
# name by name (null takes one back), files in chain order. And its stages, whether it groups them in scenarios or not.
def whole($all; $name):
  $all[$name] as $c
  | if ($c.from // null) == null then $c
    else whole($all; $c.from) as $base
      | ($base + ($c | del(.from, .set, .files)))
      | .set = ((($base.set // {}) + ($c.set // {})) | with_entries(select(.value != null)))
      | .files = ([$base.files, $c.files] | map(select(. != null) | if type == "array" then . else [.] end) | add // [])
    end;
def wholes: .configurations as $all | $all | with_entries(.key as $k | .value = whole($all; $k));
def stages: [(.stages // [])[], ((.scenarios // {})[] | (.stages // [])[])];
