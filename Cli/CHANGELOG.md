# fracjson CLI Change Log

## Unreleased

* `--help` shows a short summary, examples, and the common options, including `-a` and `-t`. `--help-all` lists every option in the same groups as the Options wiki, including the `FracturedJsonOptions` property-name aliases.
* Updated target framework to `net10.0`.

## 1.1.0

Updated to use FracturedJson library version 5.1.0.

## 1.0.2

Updated to use FracturedJson library version 5.0.1.

* Fixed a [bug](https://github.com/j-brooke/FracturedJson/issues/64) where a blank line after a line comment would be written before the comment line rather than after.

## 1.0.1

Set `<InvariantGlobalization>true</InvariantGlobalization>` for greater compatibility with trimmed-down OS builds.

## 1.0.0 

Initial release of the new **fracjson** CLI app.