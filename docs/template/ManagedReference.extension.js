// Local builds may have a branch that does not exist in the upstream repository.
// Use the same source location as the links in the guide.
exports.preTransform = function (model) {
  [model].concat(model.children || []).forEach(function (item) {
    if (item.source && item.source.remote && model._gitContribute) {
      item.source.remote.repo = model._gitContribute.repo;
      item.source.remote.branch = model._gitContribute.branch;
    }
  });
  return model;
};
